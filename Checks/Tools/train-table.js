// The table "kind × skill" of the game's data: for every animal ThingDef of Core and the DLCs (all active), which
// trainables the game's rule Pawn_TrainingTracker.CanAssignToTrain gives to the kind — the fields the rule reads are
// resolved through XML inheritance; no patch of the game touches them. Alongside: what the mod's training submenu
// used to call available (the kind's trainability alone), to count where the two disagree, and for which kinds the
// mod's «fully trained» can never match.
//   node train-table.js "<game>/Data"
const fs = require('fs');
const path = require('path');

const data = process.argv[2];

if (!data) {
  console.error('usage: node train-table.js <game Data folder>');
  process.exit(2);
}

const dlcs = ['Core', 'Royalty', 'Ideology', 'Biotech', 'Anomaly', 'Odyssey'];
const levels = { None: 0, Intermediate: 20, Advanced: 30 };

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
const items = (node, name) => (named(node, name)[0] ? named(named(node, name)[0], 'li').map(text) : []);
const off = (node) => (node.attrs.Inherit || '').toLowerCase() === 'false';

// The game's inheritance: what the parent has and the child lacks is appended; a list takes the parent's items it
// lacks; any other container merges the same way; a value the child gives wins.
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

    const theirsIsList = theirs.children.some((child2) => child2.name === 'li');
    const mineIsList = mine.children.some((child2) => child2.name === 'li');

    if (theirsIsList && mineIsList) {
      for (const item of theirs.children.filter((child2) => child2.name === 'li')) {
        if (!mine.children.some((child2) => child2.name === 'li' && text(child2) === text(item))) {
          mine.children.push(clone(item));
        }
      }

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
const trainables = [];
const readSkill = (def) => ({
  name: text(named(def, 'defName')[0]),
  required: named(def, 'requiredTrainability').length ? text(named(def, 'requiredTrainability')[0]) : null,
  minSize: named(def, 'minBodySize').length ? parseFloat(text(named(def, 'minBodySize')[0])) : 0,
  byDefault: named(def, 'defaultTrainable').length ? text(named(def, 'defaultTrainable')[0]) === 'true' : false,
  special: named(def, 'specialTrainable').length ? text(named(def, 'specialTrainable')[0]) === 'true' : false,
  tags: items(def, 'tags'),
});

for (const dlc of dlcs) {
  for (const file of walk(path.join(data, dlc, 'Defs'))) {
    const roots = parseXml(fs.readFileSync(file, 'utf8')).children.filter((child) => child.name === 'Defs');

    for (const def of roots.flatMap((root) => root.children)) {
      if (def.name === 'TrainableDef') {
        trainables.push(readSkill(def));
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

const matchesTag = (skill, tag) => tag === skill.name || skill.tags.includes(tag);

// The game's rule for a kind, statement for statement (Pawn_TrainingTracker.CanAssignToTrain, Odyssey active, no pawn).
function canAssign(skill, kind) {
  if (kind.untrainable.some((tag) => matchesTag(skill, tag))) {
    return false;
  }

  if (skill.special && !kind.specials.includes(skill.name)) {
    return false;
  }

  if (kind.trainable.some((tag) => matchesTag(skill, tag))) {
    return !(kind.size < skill.minSize);
  }

  if (!skill.byDefault && !skill.special) {
    return false;
  }

  if (kind.size < skill.minSize) {
    return false;
  }

  return skill.required == null || levels[kind.trainability] >= levels[skill.required];
}

const kinds = [];

for (const def of defs) {
  const node = resolve(def);
  const race = named(node, 'race')[0];

  if (!race) {
    continue;
  }

  const field = (name) => (named(race, name).length ? text(named(race, name)[0]) : null);
  kinds.push({
    def: text(named(node, 'defName')[0]),
    dlc: def.dlc,
    intelligence: field('intelligence'),
    flesh: field('fleshType'),
    trainability: field('trainability'),
    size: named(race, 'baseBodySize').length ? parseFloat(text(named(race, 'baseBodySize')[0])) : 1,
    untrainable: items(race, 'untrainableTags'),
    trainable: items(race, 'trainableTags'),
    specials: items(race, 'specialTrainables'),
  });
}

// What the game calls an animal: no tool use (the field's default is Animal), not a mechanoid's flesh.
const animals = kinds.filter((kind) => (kind.intelligence == null || kind.intelligence === 'Animal') && kind.flesh !== 'Mechanoid');
const given = (skill, kind) => kind.trainability != null && canAssign(skill, kind);
const usedTo = (skill, kind) => kind.trainability != null && skill.required != null && levels[skill.required] <= levels[kind.trainability];

console.log(`trainables (${trainables.length}): ${trainables.map((skill) => `${skill.name}[${skill.required || '-'}${skill.minSize ? ' ' + skill.minSize : ''}${skill.special ? ' special' : ''}]`).join(', ')}`);
console.log(`defs with a race: ${kinds.length}; of them intelligence Animal and not a mechanoid: ${animals.length}`);
console.log(`animals without a trainability: ${animals.filter((kind) => kind.trainability == null).map((kind) => kind.def).join(', ') || 'none'}`);

const byLevel = {};

for (const kind of animals) {
  byLevel[kind.trainability] = (byLevel[kind.trainability] || 0) + 1;
}

console.log(`animals by trainability: ${JSON.stringify(byLevel)}`);

for (const skill of trainables) {
  const refused = animals.filter((kind) => !given(skill, kind));
  console.log(`  ${skill.name}: ${animals.length - refused.length} can, ${refused.length} cannot`);
}

const none = animals.filter((kind) => !trainables.some((skill) => given(skill, kind)));
console.log(`animals that can be trained in nothing: ${none.length} ${none.map((kind) => kind.def).join(', ')}`);

console.log('where the old submenu criterion and the game disagree (animals only):');
let wasWhite = 0;
let wasGray = 0;

for (const skill of trainables) {
  for (const kind of animals) {
    if (usedTo(skill, kind) && !given(skill, kind)) {
      wasWhite++;
      console.log(`  was white, the game refuses: ${kind.def} / ${skill.name} (${kind.trainability}, size ${kind.size}${kind.untrainable.length ? ', untrainable ' + kind.untrainable : ''})`);
    } else if (!usedTo(skill, kind) && given(skill, kind)) {
      wasGray++;
      console.log(`  was gray, the game allows: ${kind.def} / ${skill.name} (${kind.trainability}, size ${kind.size}${kind.trainable.length ? ', trainable ' + kind.trainable : ''}${kind.specials.length ? ', specials ' + kind.specials : ''})`);
    }
  }
}

console.log(`  ${wasWhite} pairs were white and are refused, ${wasGray} were gray and are allowed`);

// The mod's «fully trained» needs the kind's trainability above None and every skill that asks for no more wits
// than the kind has learned: which animals can never get there, and why.
console.log('«fully trained» of the training-level rule can never match (the mod\'s AllTrained as it stands):');

for (const kind of animals) {
  const counted = trainables.filter((skill) => skill.required != null && levels[skill.required] <= (levels[kind.trainability] ?? -1));
  const blocked = counted.filter((skill) => !given(skill, kind));
  const why = kind.trainability == null ? 'no trainability' : kind.trainability === 'None' ? 'trainability None' : blocked.length ? 'cannot learn ' + blocked.map((skill) => skill.name).join(', ') : '';

  if (why) {
    console.log(`  ${kind.def}: ${why}`);
  }
}
