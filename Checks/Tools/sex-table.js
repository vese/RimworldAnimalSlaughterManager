// The table "kind × sex and pregnancy" of the game's data: for every animal ThingDef of Core and the DLCs, what the
// game's conception chain reads — hasGenders (a pregnancy needs a female), disableMating, the reproductive flags of the
// life stages (Pawn.Sterile), the egg layer — and alongside, the gestation period, to show that 0 is not a sign of
// infertility. The fields are resolved through XML inheritance; no patch of the game is applied.
//   node sex-table.js "<game>/Data"
const fs = require('fs');
const path = require('path');

const data = process.argv[2];

if (!data) {
  console.error('usage: node sex-table.js <game Data folder>');
  process.exit(2);
}

const dlcs = ['Core', 'Royalty', 'Ideology', 'Biotech', 'Anomaly', 'Odyssey'];

function decode(raw) {
  return raw.replace(/&(#x[0-9a-f]+|#\d+|lt|gt|amp|quot|apos);/gi, (whole, entity) => {
    if (entity[0] === '#') {
      return String.fromCodePoint(entity[1].toLowerCase() === 'x' ? parseInt(entity.slice(2), 16) : parseInt(entity.slice(1), 10));
    }

    return { lt: '<', gt: '>', amp: '&', quot: '"', apos: "'" }[entity.toLowerCase()];
  });
}

// A small reader for the game's XML: elements, attributes, text; comments and declarations are skipped.
function parseXml(source) {
  const doc = { name: '#doc', attrs: {}, children: [] };
  const stack = [];
  let node = doc;
  let i = 0;

  while (i < source.length) {
    if (source.startsWith('<!--', i)) {
      i = source.indexOf('-->', i) + 3;
      continue;
    }

    if (source.startsWith('<?', i)) {
      i = source.indexOf('?>', i) + 2;
      continue;
    }

    if (source.startsWith('<![CDATA[', i)) {
      const end = source.indexOf(']]>', i);
      node.children.push({ name: '#text', text: source.slice(i + 9, end) });
      i = end + 3;
      continue;
    }

    if (source.startsWith('</', i)) {
      node = stack.pop();
      i = source.indexOf('>', i) + 1;
      continue;
    }

    if (source[i] === '<') {
      const end = source.indexOf('>', i);
      let tag = source.slice(i + 1, end);
      const selfClosing = tag.endsWith('/');

      if (selfClosing) {
        tag = tag.slice(0, -1);
      }

      const name = /^[^\s/>]+/.exec(tag)[0];
      const element = { name, attrs: {}, children: [] };
      const attributes = /([^\s=]+)\s*=\s*("([^"]*)"|'([^']*)')/g;
      let match;

      while ((match = attributes.exec(tag.slice(name.length)))) {
        element.attrs[match[1]] = match[3] !== undefined ? match[3] : match[4];
      }

      node.children.push(element);

      if (!selfClosing) {
        stack.push(node);
        node = element;
      }

      i = end + 1;
      continue;
    }

    const next = source.indexOf('<', i);
    const raw = source.slice(i, next < 0 ? source.length : next);

    if (raw.trim()) {
      node.children.push({ name: '#text', text: decode(raw) });
    }

    if (next < 0) {
      break;
    }

    i = next;
  }

  return doc;
}

const clone = (node) => ({ name: node.name, attrs: { ...node.attrs }, children: (node.children || []).map(clone), text: node.text });
const text = (node) => node.children.filter((child) => child.name === '#text').map((child) => child.text).join('').trim();
const named = (node, name) => node.children.filter((child) => child.name === name);
const off = (node) => (node.attrs.Inherit || '').toLowerCase() === 'false';

// The game's inheritance: what the parent has and the child lacks is appended; any other container merges the same
// way; a value the child gives wins.
function merge(child, parent) {
  for (const theirs of parent.children) {
    if (theirs.name === '#text' || off(theirs)) {
      continue;
    }

    const mine = child.children.find((child2) => child2.name === theirs.name);

    if (!mine) {
      child.children.push(clone(theirs));
      continue;
    }

    if (off(mine)) {
      continue;
    }

    if (theirs.children.some((child2) => child2.name !== '#text') && mine.children.some((child2) => child2.name !== '#text')) {
      merge(mine, theirs);
    }
  }
}

function walk(folder) {
  const files = [];

  for (const entry of fs.readdirSync(folder, { withFileTypes: true })) {
    const full = path.join(folder, entry.name);

    if (entry.isDirectory()) {
      files.push(...walk(full));
    } else if (entry.name.endsWith('.xml')) {
      files.push(full);
    }
  }

  return files;
}

const parents = new Map();
const defs = [];
const stages = new Map();

for (const dlc of dlcs) {
  for (const file of walk(path.join(data, dlc, 'Defs'))) {
    const roots = parseXml(fs.readFileSync(file, 'utf8')).children.filter((child) => child.name === 'Defs');

    for (const def of roots.flatMap((root) => root.children)) {
      if (def.name === 'LifeStageDef' && named(def, 'defName').length) {
        stages.set(text(named(def, 'defName')[0]), def);
      } else if (def.name === 'ThingDef') {
        if (def.attrs.Name) {
          parents.set(def.attrs.Name, def);
        }

        if ((def.attrs.Abstract || '').toLowerCase() !== 'true' && named(def, 'defName').length) {
          defs.push({ dlc, node: def });
        }
      }
    }
  }
}

const resolved = new Map();

function resolve(def, seen = new Set()) {
  if (resolved.has(def)) {
    return resolved.get(def);
  }

  const copy = clone(def.node);

  if (def.node.attrs.ParentName && parents.has(def.node.attrs.ParentName) && !seen.has(def.node.attrs.ParentName)) {
    seen.add(def.node.attrs.ParentName);
    merge(copy, resolve({ node: parents.get(def.node.attrs.ParentName) }, seen));
  }

  resolved.set(def, copy);
  return copy;
}

const kinds = [];

for (const def of defs) {
  const node = resolve(def);
  const race = named(node, 'race')[0];

  if (!race) {
    continue;
  }

  const field = (name) => (named(race, name).length ? text(named(race, name)[0]) : null);
  const stageAges = named(race, 'lifeStageAges').length ? named(named(race, 'lifeStageAges')[0], 'li') : [];
  const stageNames = stageAges.map((stage) => (named(stage, 'def').length ? text(named(stage, 'def')[0]) : text(stage)));
  const stageFlags = stageNames.map((name) => {
    const stage = stages.get(name);
    const reproductive = stage && named(stage, 'reproductive').length ? text(named(stage, 'reproductive')[0]) === 'true' : null;
    return `${name}${reproductive == null ? '' : reproductive ? '+' : '-'}`;
  });
  const comps = named(node, 'comps').length ? named(named(node, 'comps')[0], 'li') : [];

  kinds.push({
    def: text(named(node, 'defName')[0]),
    dlc: def.dlc,
    intelligence: field('intelligence'),
    flesh: field('fleshType'),
    hasGenders: field('hasGenders'),
    gestation: field('gestationPeriodDays'),
    disableMating: field('disableMating'),
    trainability: field('trainability'),
    wildness: field('wildness'),
    dryad: field('dryad'),
    eggLayer: comps.some((comp) => comp.attrs.Class === 'CompProperties_EggLayer'),
    stages: stageFlags,
    anyReproductive: stageFlags.some((flag) => flag.endsWith('+')),
    noneKnown: stageFlags.some((flag) => !flag.endsWith('+') && !flag.endsWith('-')),
  });
}

// What the game calls an animal: no tool use (the field's default is Animal), not a mechanoid's flesh.
const animals = kinds.filter((kind) => (kind.intelligence == null || kind.intelligence === 'Animal') && kind.flesh !== 'Mechanoid');
const flag = (value, yes, no) => (value == null ? no : value.toLowerCase() === 'true' ? yes : no);

console.log(`defs with a race: ${kinds.length}; animals among them: ${animals.length}`);
console.log(`races with hasGenders set to false (every race): ${kinds.filter((kind) => kind.hasGenders != null && kind.hasGenders.toLowerCase() === 'false').length}`);

for (const kind of kinds.filter((kind) => kind.hasGenders != null && kind.hasGenders.toLowerCase() === 'false')) {
  const animal = animals.includes(kind);
  console.log(`  ${animal ? 'animal' : 'other '} ${kind.def} [${kind.dlc}]${kind.flesh ? ' flesh ' + kind.flesh : ''}${kind.intelligence ? ' intelligence ' + kind.intelligence : ''}${kind.gestation != null ? ' gestation ' + kind.gestation : ''}${kind.disableMating != null ? ' disableMating ' + kind.disableMating : ''}${kind.eggLayer ? ' egg layer' : ''}${kind.dryad ? ' dryad ' + kind.dryad : ''}`);
}

const sexless = animals.filter((kind) => kind.hasGenders != null && kind.hasGenders.toLowerCase() === 'false');
console.log(`sexless animals: ${sexless.length}`);
console.log(`  the auto-slaughter takes (wildness under 1, not a dryad): ${sexless.filter((kind) => kind.dryad !== 'true' && !(parseFloat(kind.wildness) >= 1)).map((kind) => kind.def).join(', ') || 'none'}`);

console.log('gestation period of the animals:');
const gestation = {};

for (const kind of animals) {
  const key = kind.gestation == null ? 'not set' : parseFloat(kind.gestation) < 0 ? 'negative' : parseFloat(kind.gestation) === 0 ? 'zero' : 'positive';
  gestation[key] = (gestation[key] || 0) + 1;
}

console.log(`  ${JSON.stringify(gestation)}`);

for (const kind of animals.filter((kind) => kind.gestation == null || parseFloat(kind.gestation) <= 0 || kind.disableMating != null || !kind.anyReproductive || kind.eggLayer)) {
  console.log(`  ${kind.def} [${kind.dlc}]: genders ${kind.hasGenders == null ? 'default true' : kind.hasGenders}, gestation ${kind.gestation == null ? 'not set' : kind.gestation}${kind.disableMating != null ? ', disableMating ' + kind.disableMating : ''}${kind.eggLayer ? ', egg layer' : ''}, stages ${kind.stages.join(' ')}`);
}
