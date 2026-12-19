// lua-phases.mjs - a scenario in phases. The bridge stops one script after 60 s (`maxDurationMs: 60000`): the limit is
// set by the bridge itself — it is not among the arguments the runner sends (`scriptPath`, `parameters`), the mod of the
// bridge has no settings definition, and its README names no parameter for it. The start of a debug map alone takes
// about 40 s of the 60 (18.12.2026: 38.5 s, and about 3 s more for every call after it), so a scenario that needs more
// is cut into calls by the runner.
//   A line `-- @phase <name>` (column 1) starts a phase. Everything before the first marker is the head of the scenario
//   and goes with every phase. Every phase is sent as a script of its own (the head and the phase), prints its lines and
//   ends with its own `N checks, M failures`; the runner sums them. A phase keeps nothing of the one before it: what it
//   needs from the game it asks the bridge again. A scenario without markers is one call, as before.
//   splitPhases(text) -> { phased: false, parts: [{ name: '', text }] } | { phased: true, parts: [{ name, text }] }
// The marker is a comment: the bridge does not see it, and neither does the subset guard (lua-subset-check.js).
// Throws when a marker has no name (letters, digits, `_`, `-`) or a name is used twice.
const MARKER = /^-- @phase ([A-Za-z0-9_-]+)\s*$/;
const START = /^-- @phase\b/;

export function splitPhases(text) {
    const head = [];
    const phases = [];
    const names = new Set();
    let current = null;
    text.replace(/\r\n/g, '\n').split('\n').forEach((line, i) => {
        const marker = START.test(line) ? MARKER.exec(line) : null;
        if (!marker) {
            if (START.test(line)) throw new Error(`line ${i + 1}: a phase marker is "-- @phase <name>"`);
            (current ? current.lines : head).push(line);
            return;
        }
        if (names.has(marker[1])) throw new Error(`line ${i + 1}: the phase "${marker[1]}" is named twice`);
        names.add(marker[1]);
        current = { name: marker[1], lines: [] };
        phases.push(current);
    });
    if (phases.length === 0) return { phased: false, parts: [{ name: '', text: head.join('\n') }] };
    return { phased: true, parts: phases.map((phase) => ({ name: phase.name, text: [...head, ...phase.lines].join('\n') })) };
}
