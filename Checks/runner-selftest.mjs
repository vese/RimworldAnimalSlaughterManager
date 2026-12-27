#!/usr/bin/env node
// runner-selftest.mjs — the selftest of the game run runner (run-game-check.mjs) without the game and without GABS: its
// cleanup and --finish on fake runs — the configs come back, someone else's game is never stopped and keeps the configs in
// the test state, a run whose game failed to start is completed, the settings file of another mod and the test saves of the
// run are cleaned up (what was there before the run is restored and kept), the lease of a --manual run is held for the
// cleanup, then released. Ten scenarios, 20 checks (Checks/README.md, «Прогон в игре»).
//   node Checks/runner-selftest.mjs [<mod tree>]
//   The tree defaults to the repository holding this script; the runner under test is <tree>/Checks/run-game-check.mjs.
// Needs from the machine: Node.js and AGENTSDOCS_ROOT (the environment or .env of the tree — the runner takes the machine
// lock with it); no game running, and none is started while the selftest runs. The game processes are listed (read only) at
// the start and once more in the scenario C, right before the run state gets the moment its games are owned until: a real
// RimWorldWin64.exe/RimWorld.exe stops the selftest at once with one line `selftest: refused …` and exit code 1 — at the
// start before any scenario, and in C after the scenario's fake game is started. In C the runner stops as the run's own
// game every process created between the moment the run asked for the game and that written moment (startUntil) — the fake
// game of the scenario is inside; a real game started between the look and the write, a fraction of a second, would be
// inside too — hence the game is not started while the selftest runs.
// The fake runs live in a folder of their own, %TEMP%\zcode-checks\runner-selftest: a fake game root and data folder, a copy
// of ping.exe named RimWorldWin64.exe («someone else's game» or «the run's own game»), where.exe in the role of gabs.exe
// (it exits at once — «GABS failed to start»). The child processes get another TEMP, the run tag pinned (--run-tag asm: a
// RUN_TAG of the parent would rename the config copies the runner looks for) and no MACHINE_LOCK_* of the parent (matched
// in any case — the names of the environment variables are case-insensitive in Windows): the real run folder and the configs
// of the game are not touched, and the machine lock of the fake runs is the one of the fake TEMP too — the real lock is
// never taken. The fake processes are stopped by the path of their executable — the
// selftest's own only: at the end of the scenario that started them, before the exit on Ctrl+C or a termination signal, and
// the ones left by a killed selftest — at the next start, before the draft folder is recreated.
// On the screen: a PASS/FAIL line per check and the runner's lines of the scenario under it, prefixed `|`; the last line
// `selftest: N/N`; exit code 0 or 1, 130 — stopped by a signal, the fake processes stopped before the exit. About three
// minutes (two scenarios wait for the «game» to stop).
// The expectations are tied to the runner's words and its count of steps: when the runner's words or steps change, change
// them here too.
import { spawn, spawnSync } from 'node:child_process';
import crypto from 'node:crypto';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const tree = path.resolve(process.argv[2] ?? path.dirname(HERE));
const T = path.join(os.tmpdir(), 'zcode-checks', 'runner-selftest');
const tmp = path.join(T, 'tmp'), root = path.join(T, 'game'), data = path.join(T, 'data'), cfg = path.join(data, 'Config');
// The mutated copies of the runner lie in the tree's layout: the runner imports Tools/lua-phases.mjs next to itself
const copies = path.join(T, 'copies', 'Checks');
const fakeDir = path.join(T, 'fake-game'), fakeExe = path.join(fakeDir, 'RimWorldWin64.exe');
const where = path.join(process.env.SystemRoot || '', 'System32', 'where.exe'); // SystemRoot is validated below, before the draft is recreated
const runner = path.join(tree, 'Checks', 'run-game-check.mjs');
const common = ['--tree', tree, '--root', root, '--data', data, '--gabs', where, '--run-tag', 'asm']; // the tag is pinned: the fake backups are <name>.asm-backup
const sha = (s) => crypto.createHash('sha256').update(s).digest('hex');
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const MODS = '<?xml version="1.0" encoding="utf-8"?>\r\n<ModsConfigData>\r\n  <version>1.7</version>\r\n  <activeMods>\r\n    <li>ludeon.rimworld</li>\r\n  </activeMods>\r\n  <knownExpansions />\r\n</ModsConfigData>\r\n';
const PREFS = 'Prefs\r\n  <runInBackground>False</runInBackground>\r\n  <devMode>False</devMode>\r\n  <autosaveIntervalDays>1</autosaveIntervalDays>\r\n';
const KEPT_SETTINGS = '<?xml version="1.0" encoding="utf-8"?>\r\n<Settings>\r\n  <otherMod>42</otherMod>\r\n</Settings>\r\n'; // a settings file of another mod, there before the run — restored from its backup
const KEPT_SETTINGS_LEFT = KEPT_SETTINGS.replace('<otherMod>42</otherMod>', '<otherMod>43</otherMod>'); // what the run left in the settings file — not the copy's content: the restore from the copy changes the file and is seen
const KEPT_SAVE = 'acheck_before.rws', RUN_SAVE = 'acheck_run.rws'; // the player's own test save — stays; the run's own — removed
const saves = (n) => path.join(data, 'Saves', n);
const file = (n) => path.join(cfg, n);
const read = (n) => fs.readFileSync(file(n), 'utf8');
const has = (n) => fs.existsSync(file(n));
const alive = (pid) => { try { process.kill(pid, 0); return true; } catch { return false; } };
const results = [];
let serial = 0;

// UTF-8 for the output: the redirected stdout is written in the console codepage, and a non-ASCII path of the draft would
// come back mangled — isFake would not recognize the selftest's own fake processes. Bounded by a timeout like in the runner
// (run-game-check.mjs): a hung WMI/PowerShell ends the selftest with a refusal, it does not hang forever
const ps = (script) => spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', Buffer.from(`[Console]::OutputEncoding = [Text.Encoding]::UTF8; ${script}`, 'utf16le').toString('base64')], { encoding: 'utf8', timeout: 60000 });
const tailOf = (r) => (r.stderr || r.stdout || String(r.error?.message ?? 'no output')).trim().slice(-300);
const psq = (s) => s.replace(/'/g, "''"); // a single quote in the path would end the PS literal — the rest of the path would run as code
const isFake = (p) => p.exe.toLowerCase().startsWith(`${fakeDir}${path.sep}`.toLowerCase());
// The game's processes (pid, name, the path of the executable): facts only, nothing is touched. The path is empty when it
// cannot be read — such a process is not a fake of the selftest.
function listGame() {
    const filter = ['RimWorld.exe', 'RimWorldWin64.exe'].map((n) => `Name='${n}'`).join(' OR ');
    const r = ps(`$ErrorActionPreference='Stop'; Get-CimInstance Win32_Process -Filter "${filter}" | ForEach-Object { '{0}|{1}|{2}' -f $_.ProcessId, $_.Name, $_.ExecutablePath }`);
    if (r.status !== 0) throw new Error(`cannot list the game processes: ${tailOf(r)}`);
    return r.stdout.split(/\r?\n/).map((l) => l.trim()).filter(Boolean).map((l) => { const [pid, name, exe] = l.split('|'); return { pid: Number(pid), name, exe: exe ?? '' }; }).filter((p) => Number.isFinite(p.pid));
}
// The selftest's own fake processes only: by the path of their executable — StartsWith, not a wildcard: `[` and `]` in the
// path are a character class for -like, a bracketed temp path would match nothing and the fakes would live on. Returns
// what stopped it, or an empty string.
function killFakes() {
    const r = ps(`Get-CimInstance Win32_Process -Filter "Name='RimWorldWin64.exe'" | Where-Object { $_.ExecutablePath -ne $null -and $_.ExecutablePath.StartsWith('${psq(fakeDir)}\\', [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }`);
    return r.status === 0 ? '' : `cannot stop the fake processes: ${tailOf(r)}`;
}
const realGame = () => listGame().filter((p) => !isFake(p));
const gameList = (list) => list.map((p) => `${p.name} pid ${p.pid}${p.exe ? ` (${p.exe})` : ''}`).join(', ');
// The selftest stops with one line and exit code 1: a real game, the game processes that cannot be listed, fake processes that do not stop
const refuse = (why) => { const not = killFakes(); console.log(`\nselftest: refused — ${why}; the game is not touched${not ? ` (${not})` : ''}`); process.exit(1); };
// Ctrl+C or a termination signal: the fake processes are detached and would live on — they are stopped before the exit.
// A killed selftest cannot do it: its fake processes are stopped by the next start.
for (const sig of ['SIGINT', 'SIGTERM', 'SIGBREAK', 'SIGHUP'].filter((s) => s in os.constants.signals)) process.on(sig, () => { killFakes(); console.log(`\nselftest: stopped by ${sig} — the fake processes are stopped`); process.exit(130); });
let real = [];
// Left by a killed selftest: its fake processes go first — their executable lies in the draft folder, which is recreated here.
// A real game stops the selftest before the draft folder is touched too.
try {
    const not = killFakes();
    for (let i = 0; i < 5 && (real = listGame()).some(isFake); i++) await sleep(400);
    if (real.some(isFake)) refuse(`the fake processes of an interrupted run do not stop (${gameList(real.filter(isFake))})`);
    if (not) refuse(not);
} catch (e) { refuse(e.message); }
real = real.filter((p) => !isFake(p));
if (real.length) refuse(`the game is running (${gameList(real)}) — no scenario has run; stop the game and run the selftest again`);
// The outside inputs — SystemRoot, the argument and the machine lock root: a wrong one fails below with a bare
// TypeError/ENOENT or a stack of an import, after the draft folder is already gone; refuse here, before it is recreated
const sys32 = path.join(process.env.SystemRoot || '', 'System32');
if (!fs.existsSync(path.join(sys32, 'where.exe')) || !fs.existsSync(path.join(sys32, 'ping.exe'))) refuse(`SystemRoot holds no System32\\where.exe/ping.exe (${process.env.SystemRoot || 'unset'}) — the fake game cannot be made`);
if (!fs.existsSync(runner) || !fs.existsSync(path.join(tree, 'Checks', 'Tools', 'lua-phases.mjs'))) refuse(`the mod tree is wrong: ${runner} or its Tools/lua-phases.mjs is missing`);
// AGENTSDOCS_ROOT for the lease helper of the scenario J: the same lookup and parsing as the runner's (readEnvFile of
// run-game-check.mjs — a missing file is empty, the BOM is stripped, lines are trimmed); the helper gets the root with the
// child's environment (go() passes the parent's), a missing module is a one-line refusal here, before the draft is recreated
function readEnv(envFile) {
    const env = {};
    if (!fs.existsSync(envFile)) return env;
    for (const raw of fs.readFileSync(envFile, 'utf8').split(/\r?\n/)) {
        const line = raw.replace(/^\uFEFF/, '').trim();
        if (!line || line.startsWith(';')) continue;
        const eq = line.indexOf('=');
        if (eq < 0) continue;
        env[line.slice(0, eq).trim()] = line.slice(eq + 1).trim();
    }
    return env;
}
const lockRoot = process.env.AGENTSDOCS_ROOT || readEnv(path.join(tree, '.env')).AGENTSDOCS_ROOT || '';
if (!lockRoot || !fs.existsSync(path.join(lockRoot, 'tools', 'machine-lock.mjs'))) refuse(`machine-lock.mjs is not found: set AGENTSDOCS_ROOT (the environment or .env of the tree, see .env.example) — the lease of the scenario J cannot be taken`);
process.env.AGENTSDOCS_ROOT = lockRoot;

fs.rmSync(T, { recursive: true, force: true });
for (const d of [cfg, path.join(data, 'Logs'), path.join(data, 'Saves'), path.join(copies, 'Tools'), fakeDir, root]) fs.mkdirSync(d, { recursive: true });
fs.writeFileSync(path.join(root, 'RimWorldWin64.exe'), '');
fs.copyFileSync(path.join(process.env.SystemRoot, 'System32', 'ping.exe'), fakeExe);
fs.copyFileSync(path.join(tree, 'Checks', 'Tools', 'lua-phases.mjs'), path.join(copies, 'Tools', 'lua-phases.mjs'));
// Takes and queries the lease of a --manual run (the scenario J) as a child of the fake TEMP: the same module and the same
// lock folder (computed from that TEMP, MACHINE_LOCK_* stripped by go()) the runner's children see — the parent's own TEMP
// holds the real lock. The lock root comes with the child's environment — resolved and checked before the draft was recreated
const leaseHelper = path.join(T, 'lease-helper.mjs');
fs.writeFileSync(leaseHelper, [
    "import path from 'node:path';",
    "import { pathToFileURL } from 'node:url';",
    "const [mode] = process.argv.slice(2);",
    "const root = process.env.AGENTSDOCS_ROOT || '';",
    "const mod = await import(pathToFileURL(path.join(root, 'tools', 'machine-lock.mjs')).href);",
    "if (mode === 'acquire') console.log((await mod.acquire('game', { what: 'runner-selftest: the lease of a manual run', label: 'asm', waitMs: 0, leaseMs: 5 })).token);",
    "else console.log(mod.holders().games.map((r) => r.id).join(','));",
].join('\n'));

// The original configs are in place, no copies and no run
function fresh() {
    fs.writeFileSync(file('ModsConfig.xml'), MODS);
    fs.writeFileSync(file('Prefs.xml'), PREFS);
    fs.writeFileSync(path.join(data, 'Logs', 'Player.log'), '');
    for (const f of fs.readdirSync(cfg)) if (f.endsWith('-backup') || /^Mod_.+\.xml$/.test(f)) fs.unlinkSync(path.join(cfg, f));
    for (const f of fs.readdirSync(path.join(data, 'Saves'))) fs.unlinkSync(path.join(data, 'Saves', f));
    fs.rmSync(path.join(tmp, 'zcode-checks'), { recursive: true, force: true });
}
// An open run: the configs in the test state, the copies in place
function openRun(extra = {}) {
    const dir = path.join(tmp, 'zcode-checks', 'asm-run', `20261213-0${++serial}0000-1111`);
    fs.mkdirSync(dir, { recursive: true });
    // A non-empty before: the settings file of another mod was there before the run (with its backup), one test save of the
    // run is new and one was there before — restoreConfigs has what to give back and what to remove, and the selftest's
    // checks see both
    fs.writeFileSync(path.join(dir, 'state.json'), JSON.stringify({ touched: true, finished: false, mode: 'manual', tag: 'asm',
        before: { mods: sha(MODS), prefs: sha(PREFS), settings: [['Mod_SomeOtherMod_ASMMod.xml', sha(KEPT_SETTINGS)]], testSaves: [KEPT_SAVE] }, playerLogMark: { size: 0, ino: 0, birthtimeMs: 0 },
        startRequestedAt: 0, gamePids: [], ...extra }));
    fs.writeFileSync(file('ModsConfig.xml'), MODS.replace('ludeon.rimworld', 'ludeon.rimworld</li>\r\n    <li>brrainz.harmony'));
    fs.writeFileSync(file('Prefs.xml'), PREFS.replace('<runInBackground>False', '<runInBackground>True'));
    fs.writeFileSync(file('Mod_SomeOtherMod_ASMMod.xml'), KEPT_SETTINGS_LEFT);
    fs.writeFileSync(saves(KEPT_SAVE), 'there before the run');
    fs.writeFileSync(saves(RUN_SAVE), 'made by the run');
    fs.copyFileSync(path.join(dir, 'state.json'), path.join(dir, 'state.before.json'));
    for (const n of ['ModsConfig.xml', 'Prefs.xml', 'Mod_SomeOtherMod_ASMMod.xml']) fs.writeFileSync(`${file(n)}.asm-backup`, n === 'ModsConfig.xml' ? MODS : n === 'Prefs.xml' ? PREFS : KEPT_SETTINGS);
    return dir;
}
const stateOf = (dir) => JSON.parse(fs.readFileSync(path.join(dir, 'state.json'), 'utf8'));
const go = (file_, args, timeout = 180000) => {
    // The children get no MACHINE_LOCK_* of the parent, in any case (another lock folder, a lock held by the wrapper):
    // the lock of the fake runs is the one of the fake TEMP
    const env = { ...process.env, TEMP: tmp, TMP: tmp };
    for (const k of Object.keys(env)) if (/^MACHINE_LOCK_/i.test(k)) delete env[k];
    const r = spawnSync(process.execPath, [file_, ...args], { env, encoding: 'utf8', timeout });
    return { code: r.status, out: `${r.stdout ?? ''}${r.stderr ?? ''}` };
};
const finish = (file_ = runner) => go(file_, ['--finish', ...common]);
function startFake() {
    const ch = spawn(fakeExe, ['-n', '900', '127.0.0.1'], { detached: true, stdio: 'ignore', windowsHide: true });
    ch.unref();
    return ch.pid;
}
function check(name, ok, facts) { results.push({ name, ok }); console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${facts ? ` — ${facts}` : ''}`); }
function show(out) { for (const l of out.split(/\r?\n/).filter(Boolean)) console.log(`    | ${l}`); }
function expect(name, res, { code, lines = [], notLines = [] }) {
    const bad = [];
    if (res.code !== code) bad.push(`exit ${res.code}, waited ${code}`);
    for (const re of lines) if (!re.test(res.out)) bad.push(`no line /${re.source}/`);
    for (const re of notLines) if (re.test(res.out)) bad.push(`unexpected /${re.source}/`);
    check(name, bad.length === 0, bad.join('; '));
    show(res.out);
}
const mutated = (name, from, to) => {
    const src = fs.readFileSync(runner, 'utf8');
    const hits = src.split(from).length - 1;
    if (hits !== 1) throw new Error(`mutation ${name}: ${hits} hits of ${from}`);
    const file_ = path.join(copies, `${name}.mjs`);
    fs.writeFileSync(file_, src.replace(from, () => to));
    return file_;
};

try {
    // A. an open run, no game: --finish gives the configs back
    fresh();
    let dir = openRun();
    let r = finish();
    expect('A --finish, no game: restores', r, { code: 0, lines: [/^ok   machine lock: game, free$/m, /^ok   stop game: not running$/m, /^ok   restore configs: sha256 .*; 3 backups removed; 0 mod settings file\(s\) removed; 1 test saves removed; 1 that were there before the run kept$/m, /^PASS 4\/4$/m] });
    check('A configs and backups', read('ModsConfig.xml') === MODS && read('Prefs.xml') === PREFS && !has('ModsConfig.xml.asm-backup') && !has('Prefs.xml.asm-backup') && stateOf(dir).finished === true);
    check('A settings file and test saves', read('Mod_SomeOtherMod_ASMMod.xml') === KEPT_SETTINGS && !has('Mod_SomeOtherMod_ASMMod.xml.asm-backup') && fs.existsSync(saves(KEPT_SAVE)) && !fs.existsSync(saves(RUN_SAVE)));

    // B. an open run that asked for no game, and someone else's game is running: nothing is touched
    fresh();
    dir = openRun();
    await sleep(200);
    const foreign = startFake();
    await sleep(2500);
    r = finish();
    expect('B --finish, someone else\'s game: nothing touched', r, { code: 1, lines: [
        new RegExp(`^ok   stop game: not running; someone else's game is running \\(RimWorldWin64\\.exe pid ${foreign}\\), untouched — the configs stay in test state with their backups; --finish completes the run$`, 'm'),
        /^FAIL restore configs: not done: the game is not known to be off — the configs stay in test state with their backups; --finish completes the run$/m, /^FAIL 3\/4: restore configs$/m], notLines: [/games_stop/] });
    check('B game alive, configs in test state, backups kept', alive(foreign) && read('ModsConfig.xml') !== MODS && read('Prefs.xml') !== PREFS && has('ModsConfig.xml.asm-backup') && stateOf(dir).finished === false);
    killFakes();
    await sleep(800);

    // C. the run asked for the game at the moment T, the game was created after T, its pid was not seen: its own by time — stopped
    fresh();
    dir = openRun({ startRequestedAt: Date.now() });
    await sleep(300);
    const own = startFake();
    // The look (read only) goes right before the run state gets the moment its games are owned until: a real game would be
    // inside [startRequestedAt, startUntil] and C would stop it as the run's own — the selftest refuses here. The run state
    // is the selftest's own and the runner reads startUntil from it; the window between the look and the write is a
    // fraction of a second.
    try { real = realGame(); } catch (e) { refuse(e.message); }
    if (real.length) refuse(`the game started while the selftest ran (${gameList(real)}) — stopped inside the scenario C, before the step that would stop it as the run's own; the scenarios before it are done`);
    fs.writeFileSync(path.join(dir, 'state.json'), JSON.stringify({ ...stateOf(dir), startUntil: Date.now() }));
    await sleep(2500);
    r = finish();
    expect('C --finish, own game by time: stopped, then restored', r, { code: 0, lines: [
        new RegExp(`^ok   stop game: taskkill /F: pid ${own} terminated$`, 'm'), /^ok   restore configs: sha256/m, /^PASS 4\/4$/m] });
    check('C own game gone, configs restored', !alive(own) && read('ModsConfig.xml') === MODS && !has('ModsConfig.xml.asm-backup'));
    killFakes();
    await sleep(800);

    // D. the run knows the pid of its game; one more was started later: its own is stopped, the other one is not
    fresh();
    await sleep(300);
    const own2 = startFake();
    await sleep(2500);
    dir = openRun({ startRequestedAt: Date.now(), gamePids: [own2] });
    const later = startFake();
    await sleep(2500);
    r = finish();
    expect('D --finish, own by pid + a later foreign game: own stopped, foreign untouched', r, { code: 1, lines: [
        new RegExp(`^ok   stop game: taskkill /F: pid ${own2} terminated; someone else's game is running \\(RimWorldWin64\\.exe pid ${later}\\), untouched — the configs stay in test state with their backups; --finish completes the run$`, 'm'),
        /^FAIL restore configs: not done/m, /^FAIL 3\/4: restore configs$/m] });
    check('D own gone, foreign alive, configs in test state', !alive(own2) && alive(later) && read('ModsConfig.xml') !== MODS && stateOf(dir).finished === false);
    killFakes();
    await sleep(800);

    // E. the processes cannot be listed (PowerShell refused): the configs are not given back
    fresh();
    dir = openRun();
    const copy = mutated('list-fails', 'async function listGameProcesses() {', "async function listGameProcesses() { throw new Error('cannot list game processes: test');");
    r = finish(copy);
    expect('E --finish, listing fails: configs not restored', r, { code: 1, lines: [
        /^FAIL stop game: cannot list game processes: test$/m, /^FAIL restore configs: not done: the game is not known to be off — the configs stay in test state with their backups; --finish completes the run$/m,
        /^FAIL 2\/4: stop game, restore configs$/m], notLines: [/ok   restore configs/] });
    check('E configs in test state, backups kept, run open', read('ModsConfig.xml') !== MODS && has('ModsConfig.xml.asm-backup') && has('Prefs.xml.asm-backup') && stateOf(dir).finished === false);

    // F. a full run, GABS did not start (the stand-in exits): the configs are given back, no game of its own was needed
    fresh();
    r = go(runner, [...common, '--no-build', '--no-copy', '--scenario', 'mod-settings.lua']);
    expect('F full run, GABS failed to start: configs restored', r, { code: 1, lines: [/^ok   pre-checks: game not running, no copies of the configs, paths present$/m,
        /^ok   configs: mods: brrainz\.harmony, brrainz\.rimbridgeserver, vesilya\.animalslaughtermanager \+ 6 official; runInBackground=True; 0 mod settings file\(s\) kept aside$/m,
        /^FAIL game start: /m, /^ok   stop game: not running$/m, /^ok   restore configs: sha256/m, /^FAIL 5\/6: game start$/m] });
    dir = fs.readdirSync(path.join(tmp, 'zcode-checks', 'asm-run')).map((d) => path.join(tmp, 'zcode-checks', 'asm-run', d)).sort().at(-1);
    check('F configs restored, no backups, run closed', read('ModsConfig.xml') === MODS && read('Prefs.xml') === PREFS && !has('ModsConfig.xml.asm-backup') && stateOf(dir).finished === true && stateOf(dir).startRequestedAt === 0);

    // G. a full run, someone else's game is already running: stopped at the pre-checks, nothing is touched
    fresh();
    await sleep(200);
    const early = startFake();
    await sleep(2500);
    r = go(runner, [...common, '--no-build', '--no-copy', '--scenario', 'mod-settings.lua']);
    expect('G full run, foreign game before it: pre-checks stop it', r, { code: 1, lines: [
        new RegExp(`^FAIL pre-checks: game is running \\(pid ${early}\\), nothing is touched$`, 'm'), /^FAIL 0\/1: pre-checks$/m], notLines: [/stop game/, /restore configs/] });
    check('G game alive, configs untouched', alive(early) && read('ModsConfig.xml') === MODS && !has('ModsConfig.xml.asm-backup'));
    killFakes();
    await sleep(800);

    // H. someone else's game started between the pre-checks and the configs (an injection into a copy of the runner): the configs are not touched
    fresh();
    const copy2 = mutated('game-in-between', 'async function configsToTest(ctx) {',
        `async function configsToTest(ctx) { { const ch = spawn(${JSON.stringify(fakeExe.replace(/\\/g, '/'))}, ['-n', '900', '127.0.0.1'], { detached: true, stdio: 'ignore', windowsHide: true }); ch.unref(); await sleep(2500); }`);
    // The scenario is given in full: the lua folder is counted from the folder of the script, and the copy has none
    r = go(copy2, [...common, '--no-build', '--no-copy', '--scenario', path.join(tree, 'Checks', 'lua', 'mod-settings.lua')]);
    expect('H full run, foreign game since the pre-checks: configs step stops it', r, { code: 1, lines: [
        /^FAIL configs: game is running \(pid \d+\), nothing is touched$/m, /^FAIL 2\/3: configs$/m], notLines: [/stop game/, /restore configs/, /^ok   configs/] });
    check('H configs untouched, no backups', read('ModsConfig.xml') === MODS && read('Prefs.xml') === PREFS && !has('ModsConfig.xml.asm-backup') && !has('Prefs.xml.asm-backup'));
    killFakes();
    await sleep(800);

    // I. --finish with no open run
    fresh();
    r = finish();
    expect('I --finish with no open run', r, { code: 1, lines: [/^FAIL runner: no unfinished run under .*asm-run: nothing to finish$/m] });

    // J. the lease of a --manual run: --finish cleans up under it and releases it — the lock is not taken again
    fresh();
    const taken = go(leaseHelper, ['acquire'], 60000);
    const token = taken.out.split(/\r?\n/).filter(Boolean).at(-1);
    if (taken.code !== 0 || !token) refuse(`cannot take the lease of a manual run (${taken.out.trim().slice(-300) || 'no token'})`);
    dir = openRun({ machineLockToken: token });
    r = finish();
    expect('J --finish, a manual run lease: held for the cleanup, then released', r, { code: 0, lines: [
        /^ok   machine lock: game: the lease of the --manual run is held until the configs are back$/m,
        /^ok   machine lock: the lease of the --manual run is released$/m, /^PASS 5\/5$/m] });
    const holders = go(leaseHelper, ['holders'], 60000);
    check('J lease gone, run closed, settings and saves cleaned', holders.code === 0 && !holders.out.includes(token) && read('ModsConfig.xml') === MODS && read('Mod_SomeOtherMod_ASMMod.xml') === KEPT_SETTINGS && !has('ModsConfig.xml.asm-backup') && fs.existsSync(saves(KEPT_SAVE)) && !fs.existsSync(saves(RUN_SAVE)) && stateOf(dir).finished === true);
} finally {
    killFakes();
}
const failed = results.filter((x) => !x.ok);
console.log(`\nselftest: ${results.length - failed.length}/${results.length}${failed.length ? ` FAILED: ${failed.map((x) => x.name).join('; ')}` : ''}`);
process.exit(failed.length ? 1 : 0);
