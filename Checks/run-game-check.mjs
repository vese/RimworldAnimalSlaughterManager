#!/usr/bin/env node
// run-game-check.mjs — one run of the mod in the real game (RimWorld + RimBridgeServer + GABS), in one process:
// pre-checks (the game is not running, no stale copies of the configs) → build (0 warnings, 0 errors) → the mod into
// Mods\AnimalSlaughterManager → ModsConfig.xml and Prefs.xml for the test → the game, started by the script's own GABS
// client over MCP (stdio) → the scenarios of Checks\lua and the --raw calls → the game's errors in Player.log → always,
// in finally (an exception, Ctrl-C): the game stopped — only the one this run started —, the configs and the mod's
// settings restored — only when no game runs at all —, the backups and the test saves acheck_* that were not there
// before the run removed, sha256 checked. The game is one per machine: right after the pre-checks the run takes the
// common machine lock (game) itself and holds it to the end; in --manual it is a lease that lives until --finish.
//   node Checks/run-game-check.mjs [--tree <mod tree>] [--version 1.6|1.7] [--scenario <name.lua> [--param key=value]...]
//       [--ats] [--ag] [--extra-mods <id,id>] [--settings <mod settings file>] [--no-build] [--no-copy]
//       [--raw <bridge tool> --arguments '<json>']...
//   node Checks/run-game-check.mjs --manual      everything but MCP: prints the calls for an agent; --finish ends it
//   node Checks/run-game-check.mjs --finish [--pid <pid>]... [--result "<scenario>: N checks, M failures"]...
//       stops the game of an unfinished run (killed, or --manual) — the one started for it, never someone else's: known
//       by the pids it saw or by the pids given (--pid: a --manual game is known by pid only, or by nothing) —, reads
//       Player.log, restores the configs
//   Paths: --root, --data, --gabs → the environment (RIMWORLD_GAME_DIR, RIMWORLD_DATA_DIR, GABS_EXE) → .env of the tree.
//   --tree defaults to the repository holding this script, --version to 1.7 (the assemblies counted as the tested ones).
//   --ats adds Animal Traits System to the test mods and gives every scenario the parameter ats=true (false without the flag).
//   --ag adds Animal Genetics (Mlie.AnimalGenetics) to the test mods after the mod and gives every scenario the parameter ag=true (false without the flag).
//   Without --scenario the run is mod-settings.lua, then smoke.lua, then no-condition-entry.lua, then alert-click.lua (Checks/README.md lists the scenarios and what they check).
//   --settings installs a prepared settings file of the mod for the run (the game's own file is backed up with the configs).
//   --game-id (rimworld), --run-tag (names the copies of the configs; asm by default), --call-timeout (seconds per bridge
//   call, 30), --scenario-timeout (seconds per scenario call, 240: a scenario that starts a debug game generates the map
//   inside its call — 18.12.2026 it did not fit in 30 s; the bridge itself stops one script after 60 s, so such a scenario is
//   written in phases — Tools/lua-phases.mjs), --lock-wait (seconds to wait for the machine lock, 900),
//   --lock-lease (minutes of the lock in --manual, 30). The second and the next scenarios get the map from the main menu.
//   A folder of the mod in the game that held another build is kept whole under the run folder before the copy replaces it.
// On the screen: one line per step, the last line `PASS n/m` or `FAIL n/m: <steps>`; exit code 0 or 1.
// The full log: %TEMP%\zcode-checks\asm-run\<time stamp>\run.log. Tokens reach neither the log nor the screen.
// The machine lock is tools\machine-lock.mjs of the instructions repository (AGENTSDOCS_ROOT: the environment, then
// .env of the tree). A game someone else started is never stopped; while it runs the configs stay in test state, with
// their backups, and --finish completes the run.
import { spawn } from 'node:child_process';
import crypto from 'node:crypto';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { splitPhases } from './Tools/lua-phases.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.dirname(HERE);
const RUNS_ROOT = path.join(os.tmpdir(), 'zcode-checks', 'asm-run');
const GAME_PROCESSES = ['RimWorld.exe', 'RimWorldWin64.exe'];
const MOD_FOLDER = 'AnimalSlaughterManager';
const MOD_PACKAGE = 'vesilya.animalslaughtermanager';
const MOD_DLLS = ['AnimalSlaughterManager.dll', 'AnimalSlaughterManager.Integrations.AnimalTraitsSystem.dll', 'AnimalSlaughterManager.Integrations.AnimalGenetics.dll'];
const MOD_SETTINGS_CLASS = 'ASMMod';
const TEST_SAVE_PREFIX = 'acheck_';
const ATS_MOD = 'luved.animaltraits';
const AG_MOD = 'mlie.animalgenetics'; // Animal Genetics (Continued)
const BRIDGE_MOD = 'brrainz.rimbridgeserver';
const OFFICIAL_MODS = ['ludeon.rimworld', 'ludeon.rimworld.royalty', 'ludeon.rimworld.ideology', 'ludeon.rimworld.biotech',
    'ludeon.rimworld.anomaly', 'ludeon.rimworld.odyssey'];
const RUN_LUA_TOOL = 'rimworld_rimbridge_run_lua_file';
const CORE_TOOLS = ['games_status', 'games_start', 'games_connect', 'games_call_tool', 'games_stop', 'games_get_attention', 'games_ack_attention', 'games_tool_names'];
const MAX_FAIL_LINES = 6;
const CONFIG_FILES = ['ModsConfig.xml', 'Prefs.xml'];
const DEFAULT_SCENARIOS = ['mod-settings.lua', 'smoke.lua', 'no-condition-entry.lua', 'alert-click.lua']; // without --scenario: mod-settings needs no map, then the map starts and no-condition-entry walks the kind dialog, then the alert on a map
const GAME_START_LIMIT = 300000; // the limit of the call games_start (270 s) with its reserve: a game process of this run is created within it

const USAGE = `usage: node run-game-check.mjs [--tree <mod tree>] [--version 1.6|1.7] [--scenario <name.lua> [--param key=value]...] [--ats] [--ag]
       [--extra-mods <id,id>] [--settings <file>] [--no-build] [--no-copy] [--raw <bridge tool> --arguments '<json>']...
       [--manual | --finish [--pid <pid>]... [--result "<scenario>: N checks, M failures"]...]
       [--root <game root>] [--data <data dir>] [--gabs <gabs.exe>] [--game-id rimworld] [--run-tag asm] [--call-timeout 30] [--scenario-timeout 240]
       [--lock-wait 900] [--lock-lease 30]`;

// --- interruption (Ctrl-C): the first signal winds the steps down and starts the cleanup, the next one skips the waits in it
class Interrupted extends Error { constructor() { super('interrupted'); } }
class StepError extends Error {}
const ctl = { count: 0, listeners: new Set(), abort() { this.count += 1; for (const f of [...this.listeners]) f(); this.listeners.clear(); } };
for (const sig of ['SIGINT', 'SIGBREAK', 'SIGHUP']) {
    process.on(sig, () => { console.log(`interrupted (${sig}): stopping the game and restoring configs; one more ${sig} skips waiting`); ctl.abort(); });
}
const bail = (what, e) => { // a failure of the runner itself: winds the steps down; a hung cleanup is dropped after 30 s
    console.log(`FAIL runner: ${what} ${errMsg(e)}`); log(CUR, stack(e)); ctl.abort();
    setTimeout(() => { console.log('FAIL runner: cleanup did not finish in 30 s, exiting; run --finish'); process.exit(1); }, 30000).unref();
};
process.on('unhandledRejection', (e) => bail('unhandled rejection', e));
process.on('uncaughtException', (e) => bail('exception', e));
const sleep = (ms) => new Promise((resolve) => { const f = () => { clearTimeout(t); resolve(); }; const t = setTimeout(() => { ctl.listeners.delete(f); resolve(); }, ms); ctl.listeners.add(f); });

// --- log: everything goes to run.log, only step lines and the tally to the screen; tokens are masked
// a field is secret by its whole name: token, secret, key, password, auth, credential (GABP_TOKEN, apiKey), but not authoringTips
const SECRET_WORD = /^(?:token|secret|key|password|passwd|pwd|auth|authorization|credential|apikey)s?$/i;
const SECRET_KEY = { test: (k) => k.replace(/([a-z0-9])([A-Z])/g, '$1_$2').split(/[^A-Za-z0-9]+/).some((w) => SECRET_WORD.test(w)) };
const SECRET_TEXT = /(\b[\w-]*(?:token|secret|key|password|authorization)\b["']?\s*[:=]\s*)(?![\s<])((?:\\?")[^"]*\\?"|'[^']*'|[^\s,;}"'\\]+)/gi;
const mask = (val) => { const q = val[0] === '\\' ? '\\"' : val[0] === '"' ? '"' : val[0] === "'" ? "'" : ''; return q + '<redacted>' + q; }; // the quotes stay: masking its own output again is harmless
const redactText = (s) => String(s).replace(SECRET_TEXT, (m, pre, val) => pre + mask(val));
function redact(v) {
    if (typeof v === 'string') { // a JSON string (content[0].text of a reply) is parsed as data, to mask fields without breaking the rest
        const t = v.trim();
        if (/^[[{]/.test(t)) { try { return JSON.stringify(redact(JSON.parse(t))); } catch { /* not JSON */ } }
        return redactText(v);
    }
    if (Array.isArray(v)) return v.map(redact);
    if (v && typeof v === 'object') { const o = {}; for (const [k, x] of Object.entries(v)) o[k] = SECRET_KEY.test(k) ? '<redacted>' : redact(x); return o; }
    return v;
}
const safeJson = (v) => { try { return JSON.stringify(redact(v)); } catch { return '<unserializable>'; } };
const errMsg = (e) => (e instanceof Interrupted ? 'interrupted' : String(e?.message ?? e).slice(0, 400));
const stack = (e) => (e instanceof Interrupted ? 'interrupted' : String(e?.stack ?? e));
const stamp = () => { const d = new Date(), p = (n) => String(n).padStart(2, '0'); return `${d.getFullYear()}${p(d.getMonth() + 1)}${p(d.getDate())}-${p(d.getHours())}${p(d.getMinutes())}${p(d.getSeconds())}`; };

let CUR = null; // the context of the current run (for the runner's messages before and after the steps)
function makeContext(opts, paths, mode, runDir) {
    fs.mkdirSync(runDir, { recursive: true });
    const ctx = { opts, paths, mode, runDir, gameId: opts.gameId, tag: opts.runTag, steps: [], notes: { fails: [], errors: [] },
        logFd: fs.openSync(path.join(runDir, 'run.log'), mode === 'finish' ? 'a' : 'w'), touched: false, leaveOpen: false, finished: false,
        interrupted: false, gabs: null, gameOff: false, attentions: 0, createdAt: Date.now(), startRequestedAt: 0, startUntil: 0, gamePids: [], callTimeout: opts.callTimeout, scenarioTimeout: opts.scenarioTimeout,
        machineLock: null, machineLockToken: '' };
    // startRequestedAt: when the run asked for the game (0 — it never did); startUntil: the latest moment a game process
    // created for that request appears; gamePids: the game's processes it saw then. gameOff: seen that no game runs — the
    // only condition to touch the configs again. All of them are in state.json for --finish, with the lease of --manual.
    CUR = ctx;
    log(ctx, `=== asm run-game-check ${mode} ${path.basename(runDir)}; node ${process.version}; args ${safeJson(process.argv.slice(2))}`);
    return ctx;
}
function log(ctx, msg) { if (!ctx?.logFd) return; try { fs.writeSync(ctx.logFd, redactText(`[${new Date().toISOString().slice(11, 19)}] ${msg}\n`)); } catch { /* the log is unavailable */ } }
function logj(ctx, label, value) { log(ctx, `${label} ${safeJson(value)}`); }
function screen(ctx, msg) { log(ctx, msg); console.log(redactText(msg)); }
function record(ctx, name, ok, detail = '') { ctx.steps.push({ name, ok }); screen(ctx, `${ok ? 'ok  ' : 'FAIL'} ${name}${detail ? ': ' + detail : ''}`); }
// A step: success is an ok line with a note; a failure is a FAIL line and the end of the dependent steps (keepGoing: the FAIL line only).
async function step(ctx, name, fn, { keepGoing = false, inCleanup = false } = {}) {
    if (ctl.count && !inCleanup) { ctx.interrupted = true; record(ctx, name, false, 'skipped: interrupted'); throw new StepError(name); }
    try { record(ctx, name, true, String((await fn()) ?? '')); return true; }
    catch (e) {
        if (e instanceof Interrupted) ctx.interrupted = true;
        record(ctx, name, false, e?.detail || errMsg(e));
        log(ctx, `step "${name}" failed: ${stack(e)}`);
        if (keepGoing) return false;
        throw new StepError(name);
    }
}

// --- arguments and paths
function parseArgs(argv) {
    const a = { tree: REPO, version: '1.7', scenarios: [], raw: [], extraMods: [], settings: '', noBuild: false, noCopy: false, ats: false, ag: false, manual: false, finish: false,
        gameId: 'rimworld', runTag: process.env.RUN_TAG || 'asm', results: [], overrides: {}, callTimeout: 30, scenarioTimeout: 240, pids: [], lockWait: 900, lockLease: 30 };
    const value = (k) => { if (!argv.length) throw new Error(`missing value after ${k}\n${USAGE}`); return argv.shift(); };
    const names = { '--root': 'RIMWORLD_GAME_DIR', '--data': 'RIMWORLD_DATA_DIR', '--gabs': 'GABS_EXE' };
    while (argv.length) {
        const k = argv.shift();
        if (names[k]) a.overrides[names[k]] = value(k);
        else if (k === '--tree') a.tree = path.resolve(value(k));
        else if (k === '--version') a.version = value(k);
        else if (k === '--scenario') a.scenarios.push({ name: value(k), params: {} });
        else if (k === '--param') { // the value is JSON when it parses (a number, true, an array), else a string
            if (!a.scenarios.length) throw new Error(`--param before --scenario\n${USAGE}`);
            const v = value(k), eq = v.indexOf('='), key = eq < 0 ? v : v.slice(0, eq), raw = eq < 0 ? '' : v.slice(eq + 1);
            let val = raw; try { val = JSON.parse(raw); } catch { /* a string as it is */ }
            a.scenarios[a.scenarios.length - 1].params[key] = val;
        } else if (k === '--ats') a.ats = true;
        else if (k === '--ag') a.ag = true;
        else if (k === '--extra-mods') a.extraMods.push(...value(k).split(',').map((m) => m.trim()).filter(Boolean));
        else if (k === '--settings') a.settings = path.resolve(value(k));
        else if (k === '--raw') a.raw.push({ tool: value(k), args: {} });
        else if (k === '--arguments') {
            if (!a.raw.length) throw new Error(`--arguments before --raw\n${USAGE}`);
            a.raw[a.raw.length - 1].args = JSON.parse(value(k));
        } else if (k === '--no-build') a.noBuild = true;
        else if (k === '--no-copy') a.noCopy = true;
        else if (k === '--manual') a.manual = true;
        else if (k === '--finish') a.finish = true;
        else if (k === '--game-id') a.gameId = value(k);
        else if (k === '--run-tag') a.runTag = value(k);
        else if (k === '--call-timeout') a.callTimeout = Number(value(k)); // the limit of one bridge call, seconds
        else if (k === '--scenario-timeout') a.scenarioTimeout = Number(value(k)); // the limit of one scenario call, seconds
        else if (k === '--result') a.results.push(value(k));
        else if (k === '--pid') a.pids.push(Number(value(k))); // a game process --finish may stop (a --manual run is known by pid only)
        else if (k === '--lock-wait') a.lockWait = Number(value(k)); // seconds to wait for the machine lock
        else if (k === '--lock-lease') a.lockLease = Number(value(k)); // minutes of the machine lock in --manual
        else throw new Error(`unknown argument ${k}\n${USAGE}`);
    }
    if (a.manual && a.finish) throw new Error('--manual and --finish are separate runs');
    if (!['1.6', '1.7'].includes(a.version)) throw new Error(`--version must be 1.6 or 1.7, got ${a.version}\n${USAGE}`);
    if (!(a.callTimeout > 0)) throw new Error(`--call-timeout must be a positive number of seconds\n${USAGE}`);
    if (!(a.scenarioTimeout > 0)) throw new Error(`--scenario-timeout must be a positive number of seconds\n${USAGE}`);
    if (!(a.lockWait >= 0)) throw new Error(`--lock-wait must be a number of seconds from 0\n${USAGE}`);
    if (!(a.lockLease > 0)) throw new Error(`--lock-lease must be a positive number of minutes\n${USAGE}`);
    if (a.pids.some((p) => !(Number.isInteger(p) && p > 0))) throw new Error(`--pid must be a process id\n${USAGE}`);
    if (a.pids.length && !a.finish) throw new Error(`--pid goes with --finish: the game of a --manual run is known by its pids\n${USAGE}`);
    if (!a.scenarios.length) a.scenarios = DEFAULT_SCENARIOS.map((name) => ({ name, params: {} }));
    for (const sc of a.scenarios) { // every scenario sees --ats as its parameter ats (true or false); with --extra-mods their ids as extraMods
        sc.params.ats = a.ats;
        sc.params.ag = a.ag;
        if (a.extraMods.length) sc.params.extraMods = a.extraMods;
    }
    return a;
}
// .env of the repository: KEY=VALUE without quotes; a line starting with «;» is a comment.
function readEnvFile(file) {
    const env = {};
    if (!fs.existsSync(file)) return env;
    for (const raw of fs.readFileSync(file, 'utf8').split(/\r?\n/)) {
        const line = raw.replace(/^\uFEFF/, '').trim();
        if (!line || line.startsWith(';')) continue;
        const eq = line.indexOf('=');
        if (eq < 0) continue;
        env[line.slice(0, eq).trim()] = line.slice(eq + 1).trim();
    }
    return env;
}
function resolvePaths(opts) {
    const env = readEnvFile(path.join(opts.tree, '.env'));
    const pick = (key) => opts.overrides[key] || process.env[key] || env[key] || '';
    const keys = opts.finish ? ['RIMWORLD_GAME_DIR', 'RIMWORLD_DATA_DIR'] : ['RIMWORLD_GAME_DIR', 'RIMWORLD_DATA_DIR', 'GABS_EXE'];
    const missing = keys.filter((k) => !pick(k));
    if (missing.length) throw new Error(`machine paths not set: ${missing.join(', ')} (arguments, environment or .env of the tree; see .env.example)`);
    const root = pick('RIMWORLD_GAME_DIR'), data = pick('RIMWORLD_DATA_DIR');
    return { root, data, tree: opts.tree, sln: path.join(opts.tree, 'AnimalSlaughterManager.sln'),
        sources: path.join(opts.tree, 'Source', 'AnimalSlaughterManager'), assemblies: path.join(opts.tree, opts.version, 'Assemblies'), gabs: pick('GABS_EXE'),
        modDest: path.join(root, 'Mods', MOD_FOLDER), configDir: path.join(data, 'Config'), savesDir: path.join(data, 'Saves'), playerLog: path.join(data, 'Logs', 'Player.log'),
        luaDir: path.join(HERE, 'lua') };
}
const scenarioPath = (ctx, name) => path.resolve(ctx.paths.luaDir, /\.\w+$/.test(name) ? name : `${name}.lua`);
// The game names a mod's settings file by the mod's package id up to 1.6 and by the mod's folder from 1.7.
const settingsName = (version) => `Mod_${version === '1.7' ? MOD_FOLDER : MOD_PACKAGE}_${MOD_SETTINGS_CLASS}.xml`;
const isSettingsFile = (name) => name.endsWith(`_${MOD_SETTINGS_CLASS}.xml`);

// --- processes and child commands
function run(cmd, args, { cwd, env, timeout = 600000, abortable = true } = {}) {
    return new Promise((resolve, reject) => {
        const t0 = Date.now();
        let stdout = '', stderr = '', settled = false, killed = false;
        const finish = (err, res) => { if (settled) return; settled = true; clearTimeout(timer); ctl.listeners.delete(onAbort); err ? reject(err) : resolve(res); };
        const onAbort = () => { killed = true; ch.kill(); };
        const timer = setTimeout(() => { killed = true; ch.kill(); finish(new Error(`${path.basename(cmd)} timed out after ${timeout} ms`)); }, timeout);
        const ch = spawn(cmd, args, { cwd, env: env ? { ...process.env, ...env } : process.env, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] });
        if (abortable) ctl.listeners.add(onAbort);
        ch.stdout.on('data', (d) => { stdout += d; });
        ch.stderr.on('data', (d) => { stderr += d; });
        ch.on('error', finish);
        ch.on('close', (code) => finish(killed ? new Interrupted() : null, { code, stdout, stderr, ms: Date.now() - t0 }));
    });
}
// The game's processes (pid, name, creation time): facts only, nothing is touched.
async function listGameProcesses() {
    const filter = GAME_PROCESSES.map((n) => `Name='${n}'`).join(' OR ');
    const script = `$ErrorActionPreference='Stop'; Get-CimInstance Win32_Process -Filter "${filter}" | ForEach-Object { '{0}|{1}|{2}' -f $_.ProcessId, $_.Name, $_.CreationDate.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.fffZ') }`;
    const r = await run('powershell.exe', ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', Buffer.from(script, 'utf16le').toString('base64')], { timeout: 60000, abortable: false });
    if (r.code !== 0) throw new Error(`cannot list game processes: ${(r.stderr || r.stdout).trim().slice(-300)}`);
    return r.stdout.split(/\r?\n/).map((l) => l.trim()).filter(Boolean).map((l) => { const [pid, name, created] = l.split('|'); return { pid: Number(pid), name, createdMs: Date.parse(created) }; }).filter((p) => Number.isFinite(p.pid));
}

// --- the client to GABS: MCP over stdio, one JSON-RPC 2.0 message per line
class Gabs {
    constructor(ctx, exe) { this.ctx = ctx; this.exe = exe; this.next = 1; this.pending = new Map(); this.tools = {}; this.exit = null; }
    start() {
        this.ch = spawn(this.exe, ['server'], { stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
        let buf = '';
        this.ch.stdout.on('data', (d) => {
            buf += d; let i;
            while ((i = buf.indexOf('\n')) >= 0) { const line = buf.slice(0, i).trim(); buf = buf.slice(i + 1); if (line) this.onLine(line); }
        });
        this.ch.stderr.on('data', (d) => log(this.ctx, `gabs> ${String(d).trim()}`));
        this.ch.on('error', (e) => this.failAll(e));
        this.ch.on('close', (code) => { this.exit = code; this.failAll(new Error(`gabs exited (code ${code})`)); });
    }
    failAll(e) { for (const p of this.pending.values()) p.reject(e); this.pending.clear(); }
    onLine(line) {
        let m; try { m = JSON.parse(line); } catch { log(this.ctx, `gabs stdout (not json): ${line.slice(0, 300)}`); return; }
        const p = m?.id !== undefined ? this.pending.get(m.id) : null;
        if (!p) { logj(this.ctx, 'gabs note:', m); return; }
        this.pending.delete(m.id);
        if (m.error) p.reject(new Error(`MCP ${p.method}: ${m.error.code} ${m.error.message} ${safeJson(m.error.data ?? '').slice(0, 300)}`)); else p.resolve(m.result);
    }
    notify(method, params) { this.ch.stdin.write(JSON.stringify({ jsonrpc: '2.0', method, params }) + '\n'); }
    request(method, params, timeoutMs = 60000, { inCleanup = false } = {}) {
        if (this.exit !== null) return Promise.reject(new Error('gabs is not running'));
        if (ctl.count && !inCleanup) return Promise.reject(new Interrupted());
        const id = this.next++;
        return new Promise((resolve, reject) => {
            const onAbort = () => { this.pending.delete(id); reject(new Interrupted()); };
            this.pending.set(id, { method, resolve: (v) => { ctl.listeners.delete(onAbort); resolve(v); }, reject: (e) => { ctl.listeners.delete(onAbort); reject(e); } });
            ctl.listeners.add(onAbort);
            this.ch.stdin.write(JSON.stringify({ jsonrpc: '2.0', id, method, params }) + '\n');
            setTimeout(() => { if (this.pending.delete(id)) { ctl.listeners.delete(onAbort); reject(new Error(`MCP ${method}: no answer in ${timeoutMs} ms`)); } }, timeoutMs).unref();
        });
    }
    async call(name, args, timeoutMs, options) {
        logj(this.ctx, `>> ${name}`, args);
        let res; try { res = await this.request('tools/call', { name, arguments: args }, timeoutMs, options); } catch (e) { log(this.ctx, `<< ${name} ! ${errMsg(e)}`); throw e; }
        logj(this.ctx, `<< ${name}`, res);
        return res;
    }
    stop() { try { this.ch.stdin.end(); } catch { /* already closed */ } const ch = this.ch; setTimeout(() => { try { ch.kill(); } catch { /* already gone */ } }, 5000).unref(); }
}
async function startGabs(ctx) {
    const g = new Gabs(ctx, ctx.paths.gabs);
    g.start();
    await g.request('initialize', { protocolVersion: '2024-11-05', capabilities: {}, clientInfo: { name: 'asm-run-game-check', version: '1.0' } }, 30000);
    g.notify('notifications/initialized', {});
    const list = await g.request('tools/list', {}, 30000);
    for (const s of CORE_TOOLS) {
        const t = (list.tools || []).find((x) => x.name === s || ['__', '.', '_', ':'].some((sep) => x.name.endsWith(sep + s)));
        if (t) g.tools[s] = t.name; else if (s !== 'games_tool_names') throw new Error(`GABS tool not found: ${s}`);
    }
    logj(ctx, 'core tools', g.tools);
    return g;
}
const textOf = (res) => (Array.isArray(res?.content) ? res.content : []).map((c) => (typeof c?.text === 'string' ? c.text : '')).join('\n');
const brief = (res, n = 220) => textOf(res).trim().replace(/\s+/g, ' ').slice(0, n);
function okOf(res) {
    if (!res || res.isError === true) return false;
    const d = res.structuredContent;
    return !(d && typeof d === 'object' && (d.error || d.success === false || d.status === 'error' || d.isError === true));
}
function findAttentionId(v, depth = 0) {
    if (!v || typeof v !== 'object' || depth > 8) return null;
    if (Array.isArray(v)) { for (const x of v) { const r = findAttentionId(x, depth + 1); if (r) return r; } return null; }
    for (const [k, x] of Object.entries(v)) if (/^attention_?id$/i.test(k) && (typeof x === 'string' || typeof x === 'number') && String(x)) return String(x);
    for (const x of Object.values(v)) { const r = findAttentionId(x, depth + 1); if (r) return r; }
    return null;
}
// A call to a bridge tool; an «attention» reply is cleared: get_attention → its text to the log → ack_attention → one repeat of the call.
// seconds is the limit of the game's answer for this call (the bridge's limit is in games_call_tool.timeout, the reserve is for the way).
async function callGame(ctx, tool, args, seconds = ctx.callTimeout) {
    const g = ctx.gabs;
    const timeoutMs = seconds * 1000 + 30000;
    const send = () => g.call(g.tools.games_call_tool, { tool, arguments: args, timeout: seconds }, timeoutMs);
    let res = await send();
    if (okOf(res)) return res;
    if (/timed? ?out|timeout/i.test(textOf(res))) { ctx.gameHung = true; return res; } // the game does not answer: there is no asking it for «attention», taskkill /F waits for it
    let att;
    try { att = await g.call(g.tools.games_get_attention, { gameId: ctx.gameId }, 30000); } catch (e) { log(ctx, `get_attention failed: ${errMsg(e)}`); return res; }
    const id = findAttentionId(att.structuredContent) || findAttentionId(res.structuredContent);
    if (!id) return res;
    ctx.attentions += 1;
    log(ctx, `attention acknowledged: ${brief(att, 600)}`);
    await g.call(g.tools.games_ack_attention, { gameId: ctx.gameId, attentionId: id }, 30000);
    return await send();
}
function toolNamesOf(res) {
    const d = res.structuredContent;
    const arr = Array.isArray(d) ? d : Array.isArray(d?.tools) ? d.tools : Array.isArray(d?.names) ? d.names : null;
    if (arr) return arr.map((x) => (typeof x === 'string' ? x : x?.name)).filter(Boolean);
    return [...new Set(textOf(res).match(/\brim(?:world|bridge)_[a-z0-9_]+/gi) ?? [])];
}

// --- the machine lock (tools\machine-lock.mjs of the instructions repository, common\machine-lock.md): the game is one per machine
// The module is looked up by AGENTSDOCS_ROOT — the environment, then .env of the tree: a path of the machine stays out of the code.
async function machineLockModule(tree) {
    const root = process.env.AGENTSDOCS_ROOT || readEnvFile(path.join(tree, '.env')).AGENTSDOCS_ROOT || '';
    const file = path.join(root, 'tools', 'machine-lock.mjs');
    if (!root || !fs.existsSync(file)) {
        throw Object.assign(new Error('machine-lock.mjs is not found: set AGENTSDOCS_ROOT (the environment or .env of the tree, see .env.example)'), { detail: 'tools/machine-lock.mjs is not found (set AGENTSDOCS_ROOT) — nothing is touched' });
    }
    return import(pathToFileURL(file).href);
}
// The lock game: from right after the pre-checks (before the build — heavy work waits for a running game) to the end of
// the run. In --manual — with a lease: the runner process ends, --finish (or the lease) releases it. A run already under
// the lock of its parent (the wrapper machine-lock.mjs game -- …) only notes it.
async function takeMachineLock(ctx) {
    const mod = await machineLockModule(ctx.paths.tree);
    const o = ctx.opts;
    const h = await mod.acquire('game', { what: `run-game-check ${o.scenarios.map((sc) => sc.name).join(',')}`, label: ctx.tag, waitMs: o.lockWait, leaseMs: o.manual ? o.lockLease : 0, // the module takes seconds and minutes
        onWait: (i) => log(ctx, `machine lock: waiting ${Math.round(i.waitedMs / 1000)} s: ${i.blockers}`) });
    ctx.machineLock = h;
    if (h.token) { ctx.machineLockToken = h.token; saveState(ctx); }
    if (h.bypass) return 'game, already held by the parent process';
    return h.waitedMs >= 1000 ? `game, taken after ${Math.round(h.waitedMs / 1000)} s` : 'game, free';
}
const releaseMachineLock = (ctx) => { try { ctx.machineLock?.release(); } catch { /* already gone */ } ctx.machineLock = null; };
// The record of the lease of a --manual run while it is a lease: among the living records of the lock (the module takes an
// abandoned one away) the one with the token of the run, its leaseUntil ahead of now. findToken alone finds a record that ran
// out too (18.12.2026: --finish counted such a record a held lease while the module gave the lock to the next one).
const leaseOf = (mod, token) => {
    const rec = mod.holders().games.find((r) => r.id === token);
    return rec && Number(rec.leaseUntil) > Date.now() ? rec : null;
};

// --- the steps of a run
async function prechecks(ctx) {
    const P = ctx.paths;
    const must = [['mod tree', P.tree], ['solution', P.sln], ['game root (RimWorldWin64.exe or RimWorld.exe)', [path.join(P.root, 'RimWorldWin64.exe'), path.join(P.root, 'RimWorld.exe')]],
        ['data dir', P.data], ['ModsConfig.xml', path.join(P.configDir, 'ModsConfig.xml')], ['Prefs.xml', path.join(P.configDir, 'Prefs.xml')], ['gabs.exe', P.gabs]];
    if (!ctx.opts.noCopy) must.push(['mod About', path.join(P.tree, 'About')], ['mod assemblies (build first or drop --no-build)', P.assemblies]);
    else if (!ctx.opts.noBuild) must.push(['build output folder', P.assemblies]);
    if (ctx.opts.settings) must.push(['settings file', ctx.opts.settings]);
    for (const sc of ctx.opts.scenarios) must.push([`scenario ${sc.name}`, scenarioPath(ctx, sc.name)]);
    const absent = must.filter(([, f]) => [].concat(f).every((one) => !fs.existsSync(one))).map(([n, f]) => `${n}: ${[].concat(f).join(' | ')}`);
    if (absent.length) throw new Error(`not found: ${absent.join('; ')}`);
    const procs = await listGameProcesses(); // when they cannot be listed the run stops too: nothing has been touched
    if (procs.length) throw gameRunningError(procs);
    const copies = fs.readdirSync(P.configDir).filter((f) => /\.[\w-]+-backup$/.test(f)); // the copies of any runner of this game
    const stale = copies.filter((f) => f.endsWith(`.${ctx.tag}-backup`));
    if (stale.length) throw new Error(`stale config backup ${stale.join(', ')}: if the configs are in test state, run --finish; if they are the originals, delete the backup by hand`);
    if (copies.length) throw new Error(`the configs are in the test state of another run (${copies.join(', ')}): nothing is touched, wait until that run ends`);
    return 'game not running, no copies of the configs, paths present';
}
// A running game is someone else's: its configs are never touched. The same words before the build and right before the configs.
const gameRunningError = (procs) => Object.assign(new Error(`game is running (${procs.map((p) => `${p.name} pid ${p.pid}`).join(', ')}) — it belongs to someone else, nothing is touched`),
    { detail: `game is running (pid ${procs.map((p) => p.pid).join(', ')}), nothing is touched` });
// The summary of dotnet build in its output: «0 Warning(s)» or «Warning(s): 0», English or Russian in any case ending
// («Предупреждений: 0», «Ошибок: 0» — 18.12.2026: the Russian word comes first and ends in a letter \w does not know
// without the u flag). Null when the output has no such line.
function readBuildSummary(out) {
    const most = (word) => {
        const re = new RegExp(String.raw`^\s*(?:(\d+)\s+(?:${word})\s*$|(?:${word})\s*:\s*(\d+)\s*$)`, 'gimu');
        let n = null;
        for (const m of out.matchAll(re)) n = Math.max(n ?? 0, Number(m[1] ?? m[2]));
        return n;
    };
    return { warnings: most(String.raw`Warning\(s\)|Предупреждени\p{L}*`), errors: most(String.raw`Error\(s\)|Ошиб\p{L}*`) };
}
async function build(ctx) {
    const t0 = Date.now();
    // dotnet speaks English whatever the system language: the tail in run.log reads the same on every machine.
    const r = await run('dotnet', ['build', ctx.paths.sln, '-c', 'Release'], { cwd: ctx.paths.tree, env: { DOTNET_CLI_UI_LANGUAGE: 'en' } });
    const out = `${r.stdout}\n${r.stderr}`;
    log(ctx, `dotnet build (exit ${r.code}, ${Math.round(r.ms / 1000)} s), tail:\n${out.trim().split(/\r?\n/).slice(-12).join('\n')}`);
    const { warnings, errors } = readBuildSummary(out);
    const inline = { w: (out.match(/: warning /g) || []).length, e: (out.match(/: error /g) || []).length };
    const w = Math.max(warnings ?? 0, inline.w), e = Math.max(errors ?? 0, inline.e);
    if (r.code !== 0) throw Object.assign(new Error(`dotnet build exit ${r.code}, ${e} error(s)`), { detail: `${e} errors (exit ${r.code})` });
    if (warnings === null && errors === null && !inline.w && !inline.e) throw new Error('cannot read warnings and errors from the build output (see run.log)');
    if (w || e) throw Object.assign(new Error(`${w} warnings, ${e} errors`), { detail: `${w} warnings, ${e} errors` });
    // the build is incremental: a DLL may keep an older date — it must not be older than any source
    const newest = newestSource(ctx.paths.sources);
    for (const name of MOD_DLLS) {
        const dll = path.join(ctx.paths.assemblies, name);
        const st = fs.statSync(dll);
        if (st.mtimeMs + 2000 < newest.ms) throw new Error(`${name} is older than the sources (${newest.file}): ${dll}`);
        if (st.size === 0) throw new Error(`${name} is empty: ${dll}`);
    }
    return `0 warnings, 0 errors, ${Math.round(r.ms / 1000)} s, ${MOD_DLLS.length} DLLs of ${path.basename(ctx.paths.assemblies)}`;
}
function newestSource(dir, best = { ms: 0, file: '' }) { // the newest .cs or .csproj under the sources (without bin and obj)
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
        const f = path.join(dir, e.name);
        if (e.isDirectory()) { if (!['bin', 'obj'].includes(e.name)) newestSource(f, best); }
        else if (/[.](cs|csproj)$/.test(e.name)) { const ms = fs.statSync(f).mtimeMs; if (ms > best.ms) { best.ms = ms; best.file = f; } }
    }
    return best;
}
const filesUnder = (root, rel = '', out = []) => {
    for (const e of fs.readdirSync(path.join(root, rel), { withFileTypes: true })) {
        if (e.isDirectory()) filesUnder(root, path.join(rel, e.name), out); else out.push(path.join(rel, e.name));
    }
    return out;
};
// Whether the folder already holds the folders dirs of the tree as they are: the same files with the same bytes, PublishedFileId.txt aside.
function sameFolder(folder, tree, dirs) {
    const mine = new Set(dirs.flatMap((d) => filesUnder(tree, d))), own = path.join('About', 'PublishedFileId.txt');
    const theirs = filesUnder(folder);
    return theirs.length <= mine.size + 1 && theirs.every((f) => f === own || mine.has(f) && sha(path.join(folder, f)) === sha(path.join(tree, f)));
}
async function copyMod(ctx) {
    const { tree, modDest, root } = ctx.paths;
    if (path.basename(path.dirname(modDest)) !== 'Mods' || path.basename(modDest) !== MOD_FOLDER || !fs.existsSync(path.join(root, 'RimWorldWin64.exe')) && !fs.existsSync(path.join(root, 'RimWorld.exe'))) {
        throw new Error(`destination must be Mods\\${MOD_FOLDER} inside the game root: ${modDest}`);
    }
    // as CopyToGame.bat: About, the version folders with Assemblies, the content folders — those the tree has
    const versions = ['1.6', '1.7'].filter((v) => fs.existsSync(path.join(tree, v, 'Assemblies')));
    const content = ['Defs', 'Languages', 'Patches', 'Textures'].filter((d) => fs.existsSync(path.join(tree, d)));
    const dirs = ['About', ...versions.map((v) => path.join(v, 'Assemblies')), ...content];
    const published = path.join(modDest, 'About', 'PublishedFileId.txt');
    const workshopId = fs.existsSync(published) ? fs.readFileSync(published) : null; // the Workshop item the folder was published under stays the folder's
    let former = '';
    if (fs.existsSync(modDest) && !sameFolder(modDest, tree, dirs)) { // the folder held another build: kept whole before the copy replaces it
        fs.cpSync(modDest, path.join(ctx.runDir, 'mod-folder-before'), { recursive: true });
        former = '; the folder of another build that was there is kept under the run folder';
    }
    // The build took minutes: the game may have been started since the pre-checks, and it loads its DLLs from this very
    // folder — checked again right before the folder goes (configsToTest checks once more before the configs).
    const procs = await listGameProcesses();
    if (procs.length) throw gameRunningError(procs);
    fs.rmSync(modDest, { recursive: true, force: true });
    for (const d of dirs) fs.cpSync(path.join(tree, d), path.join(modDest, d), { recursive: true });
    if (workshopId) fs.writeFileSync(published, workshopId);
    for (const v of versions) for (const name of fs.readdirSync(path.join(tree, v, 'Assemblies'))) {
        if (!fs.readFileSync(path.join(tree, v, 'Assemblies', name)).equals(fs.readFileSync(path.join(modDest, v, 'Assemblies', name)))) throw new Error(`copied file differs: ${v}/Assemblies/${name}`);
    }
    return `${dirs.join(', ')} → Mods\\${MOD_FOLDER}${former}`;
}
function sha(file) { try { return crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'); } catch { return null; } }
const testSaves = (P) => { try { return fs.readdirSync(P.savesDir).filter((f) => f.startsWith(TEST_SAVE_PREFIX)); } catch { return []; } };
// The mod's settings files as the game names them: every Config/Mod_*_ASMMod.xml.
const settingsFiles = (P) => { try { return fs.readdirSync(P.configDir).filter(isSettingsFile).sort(); } catch { return []; } };
function snapshot(P) {
    return { mods: sha(path.join(P.configDir, 'ModsConfig.xml')), prefs: sha(path.join(P.configDir, 'Prefs.xml')),
        settings: settingsFiles(P).map((name) => [name, sha(path.join(P.configDir, name))]), testSaves: testSaves(P) };
}
const backupFile = (ctx, name) => path.join(ctx.paths.configDir, `${name}.${ctx.tag}-backup`);
function saveState(ctx) {
    const { logFd, gabs, ...state } = ctx;
    fs.writeFileSync(path.join(ctx.runDir, 'state.json'), JSON.stringify({ ...state, paths: ctx.paths, playerLogMark: ctx.mark }, null, 1));
}
// --- the game's configs for a test (the game is off)
function readActive(xml) {
    const open = xml.indexOf('  <activeMods>'), close = xml.indexOf('  </activeMods>');
    if (open === -1 || close === -1) throw new Error('activeMods section not found in ModsConfig.xml');
    return [...xml.slice(open, close).matchAll(/<li>([^<]+)<\/li>/g)].map((m) => m[1]);
}
function writeActive(xml, mods) {
    const eol = xml.includes('\r\n') ? '\r\n' : '\n';
    const open = xml.indexOf('  <activeMods>'), close = xml.indexOf('  </activeMods>');
    return xml.slice(0, open + '  <activeMods>'.length) + eol + mods.map((m) => `    <li>${m}</li>`).join(eol) + eol + xml.slice(close);
}
function bridgePrefs(xml) { // for the bridge on an engine that draws no frames: runInBackground and devMode on (without dev mode the bridge gives no developer commands), the autosave every 30 days (the daily one is a long event that does not end without its window)
    const set = (key, to) => {
        const m = xml.match(new RegExp(`<${key}>[^<]*</${key}>`));
        if (!m) throw new Error(`${key} is not in Prefs.xml`);
        xml = xml.replace(m[0], `<${key}>${to}</${key}>`);
    };
    set('runInBackground', 'True'); set('devMode', 'True'); set('autosaveIntervalDays', '30');
    return xml;
}
const prefLine = (xml) => (xml.match(/<runInBackground>[^<]*<\/runInBackground>/) || [''])[0].replace(/<\/?runInBackground>/g, '');
async function configsToTest(ctx) {
    const P = ctx.paths;
    // The build and the copy took minutes: the game may have been started since the pre-checks
    const procs = await listGameProcesses();
    if (procs.length) throw gameRunningError(procs);
    ctx.before = snapshot(P);
    ctx.touched = true; // from here the configs are touched: the state is written before the first change
    saveState(ctx);
    for (const name of [...CONFIG_FILES, ...settingsFiles(P)]) fs.copyFileSync(path.join(P.configDir, name), backupFile(ctx, name));

    // Animal Traits System before the mod: the mod must load after it, or the game reports an ordering warning on the mod
    // Animal Genetics after the mod: the mod loads without it, the integration registers its menu with it alone
    const mods = ['brrainz.harmony', ...OFFICIAL_MODS, BRIDGE_MOD, ...(ctx.opts.ats ? [ATS_MOD] : []), MOD_PACKAGE, ...(ctx.opts.ag ? [AG_MOD] : []), ...ctx.opts.extraMods];
    const modsFile = path.join(P.configDir, 'ModsConfig.xml'), prefsFile = path.join(P.configDir, 'Prefs.xml');
    fs.writeFileSync(modsFile, writeActive(fs.readFileSync(modsFile, 'utf8'), mods));
    fs.writeFileSync(prefsFile, bridgePrefs(fs.readFileSync(prefsFile, 'utf8')));
    let settings = `${settingsFiles(P).length} mod settings file(s) kept aside`;
    if (ctx.opts.settings) {
        fs.copyFileSync(ctx.opts.settings, path.join(P.configDir, settingsName(ctx.opts.version)));
        settings = `settings installed: ${path.basename(ctx.opts.settings)} → ${settingsName(ctx.opts.version)}`;
    }
    return `mods: ${mods.filter((m) => !OFFICIAL_MODS.includes(m)).join(', ')} + ${OFFICIAL_MODS.length} official; runInBackground=${prefLine(fs.readFileSync(prefsFile, 'utf8'))}; ${settings}`;
}
function markLog(file) { try { const st = fs.statSync(file); return { size: st.size, ino: st.ino, birthtimeMs: st.birthtimeMs }; } catch { return { size: 0, ino: 0, birthtimeMs: 0 }; } }
// The part of Player.log after the mark; when the game changed the file (Player.log → Player-prev.log), the file is read from the start.
function readLogSince(file, mark) {
    let st; try { st = fs.statSync(file); } catch { return ''; }
    const offset = st.ino === mark.ino && st.birthtimeMs === mark.birthtimeMs && st.size >= mark.size ? mark.size : 0;
    const fd = fs.openSync(file, 'r'), buf = Buffer.alloc(st.size - offset);
    fs.readSync(fd, buf, 0, buf.length, offset); fs.closeSync(fd);
    return buf.toString('utf8');
}
// The last line of the new part of Player.log: where the game is stuck when a bridge call timed out.
function hangHint(ctx) {
    const lines = readLogSince(ctx.paths.playerLog, ctx.mark).split(/\r?\n/).map((l) => l.trim()).filter((l) => l && !/^at /.test(l)); // without stack frames
    const last = (lines.at(-1) ?? '').replace(/^\S+ \S+\s+/, '');
    return last ? `the game log stops at «${last.slice(0, 90)}»` : 'the game log has no new lines';
}
async function gameErrors(ctx) {
    const text = readLogSince(ctx.paths.playerLog, ctx.mark);
    const bad = text.split(/\r?\n/).filter((l) => l.includes('Exception') || l.includes('(ERROR)'));
    const reset = /SteamAPI\.Init\(\) failed|Resetting mods config/.test(text);
    log(ctx, `game error lines (${bad.length}):\n${bad.slice(0, 40).map((l) => l.slice(0, 300)).join('\n')}`);
    let detail = `${bad.length}`;
    if (reset) { ctx.notes.errors.push('note: the game reset its mods in this start (SteamAPI.Init() failed / Resetting mods config) — the config is restored from backup, run again'); detail += ', mods reset by the game'; }
    for (const l of bad.slice(0, 3)) ctx.notes.errors.push(`   ${l.trim().slice(0, 180)}`);
    if (bad.length > 3) ctx.notes.errors.push(`   … +${bad.length - 3} more, see run.log`);
    if (bad.length || reset) throw Object.assign(new Error(`game log: ${detail} error lines`), { detail });
    return detail;
}
async function gameStart(ctx) {
    ctx.gabs = await startGabs(ctx);
    const g = ctx.gabs;
    const status = await g.call(g.tools.games_status, { gameId: ctx.gameId }, 30000);
    const d0 = status.structuredContent ?? {};
    const state = d0.status ?? brief(status, 80);
    // after a killed game GABS first answers «stale-runtime-cleaned» — that is «stopped» too
    const stopped = state === 'stopped' || String(d0.statusDescription ?? '').startsWith('stopped') || d0.evidence?.verdict === 'stopped';
    if (!okOf(status) || !stopped) throw Object.assign(new Error(`game is busy: status ${state}`), { detail: `status ${state} — nothing is touched` });
    // From this moment the game's processes are this run's — and no others. Written before the start is asked: when it fails
    // or the run is interrupted, the cleanup knows whether it may stop a game at all.
    ctx.startRequestedAt = Date.now() - 5000;
    ctx.startUntil = ctx.startRequestedAt + GAME_START_LIMIT;
    ctx.mark = markLog(ctx.paths.playerLog);
    saveState(ctx);
    const t0 = Date.now();
    const res = await g.call(g.tools.games_start, { gameId: ctx.gameId, timeout: 240 }, 270000);
    if (!okOf(res)) throw new Error(`games_start: ${brief(res)}`);
    const d = res.structuredContent ?? {};
    try { // the processes seen now are known by their pids: a game someone starts later is not taken for this one
        ctx.gamePids = (await listGameProcesses()).filter((p) => p.createdMs >= ctx.startRequestedAt && p.createdMs <= ctx.startUntil).map((p) => p.pid);
    } catch { /* none seen: the creation time stays the mark */ }
    saveState(ctx);
    return `${d.code ?? d.status ?? 'started'}${d.gabpConnected ? '' : ' (bridge pending, games_connect waits)'}, ${Math.round((Date.now() - t0) / 1000)} s`;
}
async function gameConnect(ctx) {
    const g = ctx.gabs;
    const t0 = Date.now();
    const res = await g.call(g.tools.games_connect, { gameId: ctx.gameId, timeout: 240 }, 270000); // it waits for the bridge while the game loads
    if (!okOf(res)) throw new Error(`games_connect: ${brief(res)}`);
    const page = (args) => g.call(g.tools.games_tool_names, { gameId: ctx.gameId, brief: true, ...args }, 60000);
    let names = await page({ limit: 500 }), cursor = names.structuredContent?.nextCursor;
    ctx.gameTools = toolNamesOf(names);
    while (cursor && ctx.gameTools.length < 2000) { const p = await page({ limit: 500, cursor }); ctx.gameTools.push(...toolNamesOf(p)); cursor = p.structuredContent?.nextCursor; }
    if (!ctx.gameTools.includes(RUN_LUA_TOOL)) throw new Error(`${RUN_LUA_TOOL} is not among the ${ctx.gameTools.length} game tools`);
    return `${Math.round((Date.now() - t0) / 1000)} s, ${ctx.gameTools.length} game tools`;
}
// The lines of a scenario: the values of rb.print (structuredContent.output: message, value); without them the text of the reply.
function outputLines(res) {
    const lines = [], rows = res?.structuredContent?.output;
    if (Array.isArray(rows)) {
        for (const r of rows) {
            for (const v of (Array.isArray(r?.value) ? r.value : [r?.value])) if (typeof v === 'string') lines.push(v);
            if (typeof r?.message === 'string' && r.value === undefined && !/^print-\d+$/.test(r.message)) lines.push(r.message);
        }
    }
    if (lines.length) return lines;
    return (textOf(res) || safeJson(res.structuredContent ?? {})).replace(/\\n/g, '\n').replace(/\\"/g, '"').split('\n');
}
// The verdict of a scenario: the lines `FAIL …` and the last line `N checks, M failures`.
function parseVerdict(res) {
    const list = outputLines(res).map((l) => l.trim()).filter(Boolean);
    const sum = list.map((l) => l.match(/^(\d+) checks, (\d+) failures$/)).filter(Boolean).at(-1);
    const fails = list.filter((l) => /^FAIL\b/.test(l));
    return { checks: sum ? Number(sum[1]) : null, failures: sum ? Number(sum[2]) : null, fails, list };
}
function noteFails(ctx, fails) {
    for (const l of fails.slice(0, MAX_FAIL_LINES)) ctx.notes.fails.push(`   ${l.slice(0, 180)}`);
    if (fails.length > MAX_FAIL_LINES) ctx.notes.fails.push(`   … +${fails.length - MAX_FAIL_LINES} more, see run.log`);
}
// Between the maps of one session: to the main menu and wait for its scenes (else start_debug_game_ready sees the old game).
const MENU_LUA = 'local menu = rb.call("rimworld/go_to_main_menu", {})\n'
    + 'rb.assert(menu.result.success == true, "go_to_main_menu failed")\n'
    + 'local entry = rb.poll("rimbridge/get_bridge_status", {}, { timeoutMs = 25000, pollIntervalMs = 200, condition = { all = { { path = "result.state.inEntryScene", equals = true }, { path = "result.state.hasCurrentGame", equals = false }, { path = "result.state.longEventPending", equals = false } } } })\n'
    + 'rb.assert(entry.success == true, "The main menu was not reached in 25 s")\n'
    + 'return entry.result.state';
async function scenario(ctx, sc, { fromMenu = false } = {}) {
    if (fromMenu) {
        const menu = await callGame(ctx, 'rimworld_rimbridge_run_lua', { luaSource: MENU_LUA, includeStepResults: false });
        if (!okOf(menu) || menu.structuredContent?.success === false) throw new Error(`main menu before the scenario: ${brief(menu)}`);
    }
    // Without phases the scenario is one call: smoke.lua starts a debug game, and the map is generated inside it — longer
    // than a bridge call. With phases every phase is a call of its own: the bridge stops one script after 60 s, and the
    // start of a debug map takes about 40 of them (Tools/lua-phases.mjs). The verdicts of the phases are summed. A phase
    // with a line `FAIL run: …` ends the scenario — the run cannot go on (the map did not start, a mod the scenario
    // needs is off): the phases after it are not run, and their checks are not counted.
    const scripts = scenarioScripts(ctx, sc);
    const lines = [], fails = [];
    let checks = 0, failures = 0, noted = false;
    const note = () => { if (!noted) { noteFails(ctx, fails); noted = true; } };
    for (const [i, script] of scripts.entries()) {
        const res = await callGame(ctx, RUN_LUA_TOOL, { scriptPath: script.path, parameters: sc.params }, ctx.scenarioTimeout);
        const v = parseVerdict(res);
        const label = script.phase ? `${sc.name}, phase ${script.phase}` : sc.name;
        log(ctx, `scenario ${label} output:\n${v.list.join('\n')}`);
        lines.push(...v.list);
        fails.push(...v.fails.map((l) => (script.phase ? `[${script.phase}] ${l}` : l)));
        note();
        if (!okOf(res)) {
            const hint = ctx.gameHung ? hangHint(ctx) : '';
            throw new Error(`${label}: ${(brief(res) || 'call failed') + (hint ? ` — ${hint}; rerun` : '')}`);
        }
        if (v.checks === null) throw new Error(`${label}: no summary line "N checks, M failures" in the reply: ${brief(res, 160)}`);
        if (v.fails.length && v.failures === 0) throw new Error(`${label}: ${v.checks} checks, the summary says 0 failures but there are ${v.fails.length} FAIL lines`);
        checks += v.checks;
        failures += v.failures;

        if (v.fails.some((l) => l.startsWith('FAIL run:'))) break; // the scenario cannot go on: its own line says so
    }
    note();
    const detail = `${checks} checks, ${failures} failures${failures ? ` — ${fails[0] ?? ''}`.slice(0, 160) : ''}`;
    if (failures > 0) throw Object.assign(new Error(detail), { detail }); // a scenario with failures is a FAIL step
    return detail;
}
// The calls of a scenario: the file itself, or a file of its own for every phase (Tools/lua-phases.mjs), written next to
// run.log in the folder of the run. `path` is what goes to run_lua_file, `phase` the name of the phase or ''.
function scenarioScripts(ctx, sc) {
    const file = scenarioPath(ctx, sc.name);
    const text = fs.readFileSync(file, 'utf8');
    let cut;
    try {
        cut = splitPhases(text);
    } catch (e) { throw new Error(`${sc.name}: ${errMsg(e)}`); }
    if (!cut.phased) return [{ phase: '', path: file }];
    const dir = path.join(ctx.runDir, 'parts');
    fs.mkdirSync(dir, { recursive: true });
    return cut.parts.map((part, i) => {
        const path_ = path.join(dir, `${path.basename(file, '.lua')}.${i + 1}-${part.name}.lua`);
        fs.writeFileSync(path_, part.text.endsWith('\n') ? part.text : part.text + '\n');
        return { phase: part.name, path: path_ };
    });
}
// A name for --raw: the full mirrored one (rimworld_rimbridge_ping), with a slash (rimbridge/ping), or the short one (ping, run_lua_file).
function rawToolName(ctx, wanted) {
    const w = wanted.replace('/', '_').toLowerCase();
    const hits = [...new Set(ctx.gameTools)].filter((n) => n.toLowerCase() === w || n.toLowerCase().endsWith(`_${w}`));
    if (hits.length !== 1) throw new Error(hits.length ? `ambiguous tool ${wanted}: ${hits.slice(0, 5).join(', ')}` : `tool ${wanted} not found among ${ctx.gameTools.length} game tools`);
    return hits[0];
}
async function rawCall(ctx, r) {
    const res = await callGame(ctx, rawToolName(ctx, r.tool), r.args);
    if (!okOf(res)) throw new Error(brief(res) || 'call failed');
    return brief(res, 120) || 'ok';
}

// --- the manual mode: the calls for an agent
function manualCalls(ctx) {
    const say = (t) => screen(ctx, t);
    const call = (name, args) => say(`  ${name} ${JSON.stringify(args)}`);
    say('MANUAL: the game steps are yours (the MCP of your GABS session); the machine lock is yours until --finish:');
    call('games_status', { gameId: ctx.gameId }); say('    → status must be "stopped"');
    call('games_start', { gameId: ctx.gameId, timeout: 240 });
    call('games_connect', { gameId: ctx.gameId, timeout: 60 });
    for (const sc of ctx.opts.scenarios) for (const s of scenarioScripts(ctx, sc)) call(RUN_LUA_TOOL, { scriptPath: s.path, parameters: sc.params });
    for (const r of ctx.opts.raw) call(r.tool.includes('/') ? `${ctx.gameId}_${r.tool.replace('/', '_')}` : `${r.tool}  (full mirrored name)`, r.args);
    say('  on «attention»: games_get_attention → games_ack_attention {"attentionId": "<id>"} → repeat the call once');
    call('games_stop', { gameId: ctx.gameId });
    say(`then: node "${path.join(HERE, 'run-game-check.mjs')}" --finish --result "smoke: N checks, M failures"   (the configs stay in test state until then)`);
    say('  a --manual game is known to --finish by its pid only: stop the game yourself (games_stop above) or name its processes — --finish --pid <pid> [--pid <pid>]...; without them --finish stops no game');
}

// --- the cleanup: always in finally
async function waitGone(list, ms) { const t0 = Date.now(); while (Date.now() - t0 < ms) { if (!(await list()).length) return true; await sleep(1000); } return !(await list()).length; }
// The game this run may stop: the processes it saw when its own games_start answered (gamePids), or — when it saw none
// (the run was killed while the game was starting) — the game processes created between the moment it asked for the game
// and the limit of that call (startRequestedAt … startUntil): a game created later belongs to someone else. A --manual
// run asked nothing: its game is known by the pids given to --finish, or by nothing.
const ownOf = (ctx, all) => ctx.gamePids.length ? all.filter((p) => ctx.gamePids.includes(p.pid))
    : ctx.startRequestedAt && ctx.startUntil ? all.filter((p) => p.createdMs >= ctx.startRequestedAt && p.createdMs <= ctx.startUntil) : [];
const gameList = (ps) => ps.map((p) => `${p.name} pid ${p.pid}`).join(', ');
const STAY_IN_TEST = 'the configs stay in test state with their backups; --finish completes the run';
async function stopGame(ctx) {
    const mine = async () => ownOf(ctx, await listGameProcesses());
    const procs = await mine();
    let how = 'not running';
    if (procs.length) {
        const pids = procs.map((p) => p.pid).join(',');
        how = 'taskkill';
        try {
            ctx.gabs ??= await startGabs(ctx);
            const res = await ctx.gabs.call(ctx.gabs.tools.games_stop, { gameId: ctx.gameId }, 120000, { inCleanup: true });
            how = okOf(res) ? 'games_stop' : `games_stop refused (${brief(res, 100)}) → taskkill`;
        } catch (e) { how = `games_stop failed (${errMsg(e)}) → taskkill`; }
        const t0 = Date.now();
        if (await waitGone(mine, ctx.gameHung ? 5000 : 30000)) how = `${how}: pid ${pids} exited in ${Math.round((Date.now() - t0) / 1000)} s`;
        else {
            if (!ctx.gameHung) { // a hung game needs no polite closing
                for (const p of await mine()) await run('taskkill', ['/PID', String(p.pid)], { abortable: false }).catch(() => {});
                if (await waitGone(mine, 10000)) how = `taskkill (close window): pid ${pids} exited`;
            }
            if ((await mine()).length) {
                for (const p of await mine()) await run('taskkill', ['/PID', String(p.pid), '/T', '/F'], { abortable: false }).catch(() => {});
                how = (await waitGone(mine, 15000)) ? `taskkill /F: pid ${pids} terminated` : `the game would not stop: pid ${(await mine()).map((p) => p.pid).join(',')}`;
            }
        }
    }
    // The configs are restored only when no game runs at all, someone else's too: a running game holds them and writes them
    // on exit. Until that is seen the game is not known to be off, and the run stays unfinished.
    const all = await listGameProcesses(), left = ownOf(ctx, all), others = all.filter((p) => !left.some((m) => m.pid === p.pid));
    if (!all.length) { ctx.gameOff = true; return how; }
    if (left.length) return `${how} — ${STAY_IN_TEST}`;
    return `${how}; someone else's game is running (${gameList(others)}), untouched — ${STAY_IN_TEST}`;
}
async function restoreConfigs(ctx) { // only with the game off
    const P = ctx.paths;
    const done = [];
    for (const name of [...CONFIG_FILES, ...settingsFiles(P)]) {
        const backup = backupFile(ctx, name);
        if (!fs.existsSync(backup)) continue;
        fs.copyFileSync(backup, path.join(P.configDir, name));
        done.push(name);
    }
    const after = snapshot(P);
    if (after.mods !== ctx.before.mods || after.prefs !== ctx.before.prefs || JSON.stringify(after.settings) !== JSON.stringify(ctx.before.settings)) {
        throw new Error(`configs differ from the originals after the restore (${done.join(', ').slice(0, 160)}); the backups are kept`);
    }
    let backups = 0;
    for (const f of fs.readdirSync(P.configDir)) if (f.endsWith(`.${ctx.tag}-backup`)) { fs.unlinkSync(path.join(P.configDir, f)); backups += 1; }
    const kept = new Set((ctx.before.settings ?? []).map(([name]) => name));
    let removedSettings = 0;
    for (const name of settingsFiles(P)) if (!kept.has(name)) { fs.unlinkSync(path.join(P.configDir, name)); removedSettings += 1; }
    // The test saves of the run only: a save acheck_* that was there before the run is the player's and stays
    const known = new Set(ctx.before?.testSaves ?? []);
    const saves = testSaves(P).filter((name) => !known.has(name));
    for (const s of saves) fs.unlinkSync(path.join(P.savesDir, s));
    const stayed = testSaves(P).filter((name) => known.has(name)).length;
    return `sha256 of ModsConfig.xml, Prefs.xml and the mod settings equal the originals; ${backups} backups removed; ${removedSettings} mod settings file(s) removed; ${saves.length} test saves removed${stayed ? `; ${stayed} that were there before the run kept` : ''}`;
}
async function cleanup(ctx) {
    if (!ctx.touched || ctx.leaveOpen) return;
    const before = ctx.steps.length;
    try {
        try { await step(ctx, 'stop game', () => stopGame(ctx), { inCleanup: true }); }
        catch (e) { if (!(e instanceof StepError)) { record(ctx, 'cleanup', false, errMsg(e)); log(ctx, stack(e)); } }
        // The configs are edited only with the game off — and read back only when that was seen (gameOff). When the processes
        // could not be listed or a game still runs, the configs stay as they are: the run is unfinished, --finish completes it.
        if (ctx.gameOff) await step(ctx, 'restore configs', () => restoreConfigs(ctx), { inCleanup: true });
        else record(ctx, 'restore configs', false, `not done: the game is not known to be off — ${STAY_IN_TEST}`);
    } catch (e) { if (!(e instanceof StepError)) { record(ctx, 'cleanup', false, errMsg(e)); log(ctx, stack(e)); } }
    finally {
        ctx.finished = ctx.steps.slice(before).every((s) => s.ok);
        try { saveState(ctx); } catch { /* the log is closed */ }
        if (ctx.gabs) { ctx.gabs.stop(); ctx.gabs = null; }
    }
}
function summary(ctx) {
    for (const n of ctx.notes.fails) screen(ctx, n);
    for (const n of ctx.notes.errors) screen(ctx, n);
    screen(ctx, `log: ${path.join(ctx.runDir, 'run.log')}`);
    const failed = ctx.steps.filter((s) => !s.ok).map((s) => s.name);
    const n = `${ctx.steps.length - failed.length}/${ctx.steps.length}`;
    const last = failed.length ? `FAIL ${n}${ctx.interrupted ? ' (interrupted)' : ''}: ${failed.join(', ')}`
        : ctx.leaveOpen ? `MANUAL ${n}: preparation done, the game steps printed above are yours; the configs stay in test state until --finish`
            : `PASS ${n}`;
    log(ctx, last); console.log(last);
    return failed.length ? 1 : 0;
}

// --- the modes
async function fullRun(opts, P) {
    const ctx = makeContext(opts, P, opts.manual ? 'manual' : 'run', path.join(RUNS_ROOT, `${stamp()}-${process.pid}`));
    try {
        await step(ctx, 'pre-checks', () => prechecks(ctx));
        // The game is one per machine: the lock is taken before the build (heavy work waits for a running game) and held to
        // the end of the run; in --manual it is a lease that lives until --finish
        await step(ctx, 'machine lock', () => takeMachineLock(ctx));
        if (!opts.noBuild) await step(ctx, 'build', () => build(ctx));
        if (!opts.noCopy) await step(ctx, 'copy mod', () => copyMod(ctx));
        await step(ctx, 'configs', () => configsToTest(ctx));
        // the game is started by an agent: this run asked for none, so --finish knows its game by the pids given (--pid) only
        if (opts.manual) ctx.leaveOpen = true;
        else {
            await step(ctx, 'game start', () => gameStart(ctx));
            await step(ctx, 'connect', () => gameConnect(ctx));
            const queue = opts.scenarios.map((sc, i) => [`scenario ${path.basename(sc.name)}`, () => scenario(ctx, sc, { fromMenu: i > 0 })]);
            queue.push(...opts.raw.map((r) => [`raw ${r.tool}`, () => rawCall(ctx, r)]));
            for (const [name, fn] of queue) {
                if (ctx.gameHung) { record(ctx, name, false, 'skipped: the game stopped answering (the previous call timed out)'); continue; }
                await step(ctx, name, fn, { keepGoing: true });
            }
            if (!ctx.interrupted) await step(ctx, 'game errors', () => gameErrors(ctx), { keepGoing: true });
        }
    } catch (e) { if (!(e instanceof StepError)) { record(ctx, 'runner', false, errMsg(e)); log(ctx, stack(e)); } }
    finally { await cleanup(ctx); if (!ctx.leaveOpen) releaseMachineLock(ctx); } // in --manual the lease lives until --finish
    if (ctx.leaveOpen) { ctx.mark = markLog(P.playerLog); saveState(ctx); manualCalls(ctx); }
    return summary(ctx);
}
async function finishRun(opts, P) {
    const runs = fs.existsSync(RUNS_ROOT) ? fs.readdirSync(RUNS_ROOT).sort().reverse() : [];
    const open = runs.find((d) => { try { const s = JSON.parse(fs.readFileSync(path.join(RUNS_ROOT, d, 'state.json'), 'utf8')); return s.touched && !s.finished; } catch { return false; } });
    if (!open) throw new Error(`no unfinished run under ${RUNS_ROOT}: nothing to finish`);
    const state = JSON.parse(fs.readFileSync(path.join(RUNS_ROOT, open, 'state.json'), 'utf8'));
    const ctx = makeContext(opts, P, 'finish', path.join(RUNS_ROOT, open));
    // the game of the run is known by what the run wrote: it asked for the game (startRequestedAt … startUntil) and saw its
    // processes (gamePids); a --manual run asked for none and saw none — its game is the pids given with --pid
    ctx.before = state.before; ctx.touched = state.touched; ctx.startRequestedAt = state.startRequestedAt ?? 0;
    ctx.startUntil = state.startUntil ?? (state.startRequestedAt ? state.startRequestedAt + GAME_START_LIMIT : 0);
    ctx.gamePids = [...new Set([...(state.gamePids ?? []), ...opts.pids])]; ctx.mark = state.playerLogMark ?? markLog(P.playerLog);
    try {
        for (const r of opts.results) {
            const m = r.match(/^\s*(.+?)\s*:\s*(\d+) checks, (\d+) failures\s*$/);
            if (!m) throw new Error(`--result must look like "smoke: N checks, M failures", got: ${r}`);
            record(ctx, `scenario ${m[1]}`, Number(m[3]) === 0, `${m[2]} checks, ${m[3]} failures (reported by the agent)`);
        }
        // The lock of the game for the stop and the restore: the lease of a --manual run counts while it is a lease — its
        // record is alive and its leaseUntil is ahead (the module counts a lease that ran out abandoned and gives the lock to
        // the next one); it is released after the configs are back. A lease that ran out and a killed run (its lock died with
        // its process) — the lock is taken again.
        const mod = await machineLockModule(ctx.paths.tree);
        const lease = state.machineLockToken ? leaseOf(mod, state.machineLockToken) : null;
        if (lease) record(ctx, 'machine lock', true, 'game: the lease of the --manual run is held until the configs are back');
        else await step(ctx, 'machine lock', () => takeMachineLock(ctx));
        await cleanup(ctx);
        if (lease) { // released whatever the cleanup came to: the game is off or someone else's is running
            const name = mod.findToken(lease.id);
            if (name) mod.removeRecord(name);
            record(ctx, 'machine lock', true, name ? 'the lease of the --manual run is released' : 'the lease of the --manual run is not held (expired or released earlier)');
        }
        releaseMachineLock(ctx); // the lock taken here, whatever the cleanup came to; nothing when the lease was held
        if (!ctx.interrupted) await step(ctx, 'game errors', () => gameErrors(ctx), { keepGoing: true });
    } catch (e) { if (!(e instanceof StepError)) { record(ctx, 'runner', false, errMsg(e)); log(ctx, stack(e)); } releaseMachineLock(ctx); }
    return summary(ctx);
}

process.exitCode = 1;
try {
    const opts = parseArgs(process.argv.slice(2));
    const P = resolvePaths(opts);
    process.exitCode = await (opts.finish ? finishRun(opts, P) : fullRun(opts, P));
} catch (e) { console.log(`FAIL runner: ${errMsg(e)}`); log(CUR, stack(e)); process.exitCode = 1; }
if (CUR?.logFd !== undefined) { try { fs.closeSync(CUR.logFd); } catch { /* already closed */ } CUR.logFd = undefined; }
await new Promise((resolve) => setTimeout(resolve, 300));
process.exit(process.exitCode);
