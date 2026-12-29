// Breaks one line of the source of the slaughter tie-breaker signal on purpose (ASM-0098, ASM-0099; Specs/slaughter-list.md:
// «Сигналы по генетическим чертам», «Значение черт Animal Traits System», «Сигнал животного»): the deviation of a genetic trait
// and its bounds, the mirrored wildness, the mean by the genetic traits the mod counts for the animal, the unreadable value, the
// registration of the source; the share of the traits of Animal Traits System and the registration of its source; the core's
// signal — the weighted mean of the measurements by the helper of the weights with the diseases as the last measurement,
// the source's dimension, the range and the comparison (the smaller signal first) and the log line of the animal (ASM-0106).
// A harness that stays green on a broken build is no check. The caller backs the files up and restores them. A mutation
// is a literal found once in its file.
//   node mutate-genetic-trait-signals.js <worktree> <V1..V2 W1..W3 A1 M1..M4 R1 N2 T1..T5 R2 N1 C1..C19 L1..L4> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const integration = 'Source/AnimalSlaughterManager.Integrations.AnimalGenetics/';
const source = integration + 'Slaughter/GeneticTraitSlaughterSignals.cs';
const registration = integration + 'AnimalGeneticsRegistration.cs';
const api = integration + 'AgApi/AgApi.cs';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const traits = ats + 'Slaughter/TraitSlaughterSignals.cs';
const traitsRegistration = ats + 'AnimalTraitsSystemRegistration.cs';
const core = 'Source/AnimalSlaughterManager/Slaughter/SlaughterListBuilder.cs';
const helper = 'Source/AnimalSlaughterManager/Slaughter/SlaughterSignalWeightsHelper.cs';

const cut = 'Math.Max(-1f, Math.Min(1f, value - 1f))';
const mean = 'return weights == 0 ? 0f : sum / weights;';
const sanitize = 'float.IsNaN(value) || float.IsInfinity(value) ? 0f : ';
const failed = 'return (0f, type.Name, SlaughterSignalDimension.Other);';
const share = 'return count == 0 ? 0f : (good - bad) / (float)count;';

const mutations = {
  // The deviation of a direct genetic trait: no lower bound (a value under 0 %), no upper one (over 200 %).
  V1: [source, cut, 'Math.Min(1f, value - 1f)'],
  V2: [source, cut, 'Math.Max(-1f, value - 1f)'],
  // The inverted wildness — counted by the mod's own value, 1 / max(value, 0.1): the source reads it like the others;
  // the former linear mirror is back; another floor of the mod's value; the wrapper does not name it inverted.
  W1: [source, 'inverted ? Math.Max(-1f, Math.Min(1f, 1f / Math.Max(value, 0.1f) - 1f)) : ', ''],
  W2: [source, '1f / Math.Max(value, 0.1f) - 1f', '1f - value'],
  W3: [source, 'Math.Max(value, 0.1f)', 'Math.Max(value, 1f)'],
  A1: [api, 'public static bool IsGeneticTraitInverted(StatDef? geneticTrait) => geneticTrait != null && IsActive && IsGeneticTraitInvertedCore(geneticTrait);', 'public static bool IsGeneticTraitInverted(StatDef? geneticTrait) => false;'],
  // The mean: the yield genetic trait of a kind with nothing to gather is counted; the mean is over the mod's list, not
  // over the genetic traits counted for the animal.
  M1: [source, 'if (AgApi.IsYieldGeneticTrait(geneticTrait) && (pawn.def == null || !AgApi.IsGatherable(pawn.def)))', 'if (false)'],
  M2: [source, 'float mean = count == 0 ? 0f : sum / count;', 'float mean = count == 0 ? 0f : sum / AgApi.GetGeneticTraits().Count;'],
  // An unreadable value is the worst animal, not the norm.
  M3: [source, '? read : 1f;', '? read : 0f;'],
  // The quantization of the former contract (Q1–Q4: cut, half to even, another scale, signs swapped) left with it, ASM-0099:
  // the source gives the mean as it is. What stays is its return as a rounded value.
  M4: [source, 'return mean;', 'return (float)Math.Round(mean, 2);'],
  // The registration of the source; its name in the log line.
  R1: [registration, 'ServiceRegistry.Add<IPawnSlaughterSignals>(new GeneticTraitSlaughterSignals());', ''],
  N2: [source, 'public string Name => "genetic traits";', 'public string Name => "genes";'],
  // The share of the traits of Animal Traits System: the sign alone, without the share; the divisor is the number of the
  // mod's traits, not of the animal's; the bad traits count as good; an animal without traits is the worst; the flag of the
  // definition is read backwards; the source is not registered; its name in the log line.
  T1: [traits, share, 'return count == 0 ? 0f : (good - bad) > 0 ? 1f : (good - bad) < 0 ? -1f : 0f;'],
  T2: [traits, share, 'return count == 0 ? 0f : (good - bad) / (float)AtsApi.KnownTraitDefs.Count;'],
  T3: [traits, share, 'return count == 0 ? 0f : (good + bad) / (float)count;'],
  T4: [traits, share, 'return count == 0 ? -1f : (good - bad) / (float)count;'],
  T5: [traits, 'if (def.isBad)', 'if (!def.isBad)'],
  R2: [traitsRegistration, 'ServiceRegistry.Add<IPawnSlaughterSignals>(new TraitSlaughterSignals());', ''],
  N1: [traits, 'public string Name => "traits";', 'public string Name => "ATraits";'],
  // The core (ASM-0106: the weighted mean of the measurements, the diseases among them): the sum of the values instead of the
  // helper's mean; the diseases left out of the measurements; a measurement without data brings no weight to the mean; a
  // value out of the range is not cut; one that is not a number is not the norm; the larger signal goes first; the diseases
  // read backwards; a sick animal read as healthy. A failing source: the exception goes on; it is the worst animal, not no
  // data; nothing goes to the log; the fallback name is not the name of its type; the dimension of a source is not read, so
  // a source whose dimension fails is no failed source any longer.
  C1: [helper, mean, 'return sum;'],
  C2: [core, 'parts.Add((SlaughterSignalDimension.Diseases, diseases));', ''],
  C3: [helper, 'weights += weight;', 'weights += weight * (value == 0f ? 0 : 1);'],
  C4: [core, sanitize + 'Math.Max(-1f, Math.Min(1f, value)) + 0f;', sanitize + 'value;'],
  C5: [core, sanitize, ''],
  C6: [core, 'a.Signal.CompareTo(b.Signal);', 'b.Signal.CompareTo(a.Signal);'],
  C7: [core, 'float diseases = sick ? -1f : 0f;', 'float diseases = sick ? 0f : -1f;'],
  C8: [core, 'bool sick = pawn.health?.hediffSet?.AnyHediffMakesSickThought == true;', 'bool sick = false;'],
  C9: [core, failed, 'throw;'],
  C10: [core, failed, 'return (-1f, type.Name, SlaughterSignalDimension.Other);'],
  C11: [core, 'LogHelper.ErrorOnce(pawn.Map, $"The slaughter signal source {type.Name} failed on {pawn}: {exception}", key.GetHashCode());', '_ = exception;'],
  C12: [core, failed, 'return (0f, "?", SlaughterSignalDimension.Other);'],
  C19: [core, 'return (GetSourceValue(source.GetSignals(pawn)), source.Name, source.Dimension);', 'return (GetSourceValue(source.GetSignals(pawn)), source.Name, SlaughterSignalDimension.Other);'],
  // Added with the port into the tree (ASM-0116): a negative zero stays negative in the log line; an infinity is a value,
  // not no data; the parts are built even without describing the animal; without them the text is a missing string, not an
  // empty one; the parts are joined with a space, not a comma. The key of ErrorOnce — the full name of the source's type —
  // is not broken by a mutation: the stand-in's Log.ErrorOnce(text, key) does not read the key, so such a mutant would not
  // differ from the original.
  C13: [core, 'Math.Max(-1f, Math.Min(1f, value)) + 0f;', 'Math.Max(-1f, Math.Min(1f, value));'],
  C14: [core, sanitize, 'float.IsNaN(value) ? 0f : '],
  C15: [core, 'var lines = describe ? new List<string>() : null;', 'var lines = new List<string>();'],
  C16: [core, 'lines == null ? "" : string.Join(", ", lines)', 'lines == null ? null! : string.Join(", ", lines)'],
  C17: [core, 'string.Join(", ", lines)', 'string.Join(" ", lines)'],
  // C18 — the separator after the parts of the log line — left with the sickness as a key of its own (ASM-0106): nothing
  // follows the parts of the line any more.
  // The log line of the animal: the parts of the measurements dropped; a part with one decimal; the mean with one decimal;
  // the multiplier of a weight that is not the default not written.
  L1: [core, '$" ({signals.Parts})"', '""'],
  L2: [core, 'lines?.Add($"{name} {value.ToString("0.00", CultureInfo.InvariantCulture)}', 'lines?.Add($"{name} {value.ToString("0.0", CultureInfo.InvariantCulture)}'],
  L3: [core, '{signals.Signal.ToString("0.00", CultureInfo.InvariantCulture)}', '{signals.Signal.ToString("0.0", CultureInfo.InvariantCulture)}'],
  L4: [core, '{SlaughterSignalWeightsHelper.DescribeWeight(SlaughterSignalWeightsHelper.GetWeight(dimension))}', ''],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-genetic-trait-signals.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = from instanceof RegExp ? text.match(from)?.[0] : text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
