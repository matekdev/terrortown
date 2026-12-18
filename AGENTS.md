# TTT for s&box

A port of **Trouble in Terrorist Town** (Bad King Urgrain's Garry's Mod gamemode) to s&box.
**Goal: a GMod TTT player, server owner, mapper or addon author should feel at home.** Same rules, same
names, same feel. Differences come from the engine, not from taste.

> Status: starter project. Nothing is ported yet. [docs/porting.md](docs/porting.md) tracks every Lua file.

- How GMod concepts map to s&box, plus the per-file porting tracker: [docs/porting.md](docs/porting.md)
- UI: **replicate GMod TTT's UI**, numbers from the Lua, looks from `docs/ui-reference/`: [docs/ui.md](docs/ui.md)
  (read it before touching any `.razor` or `.scss`)
- Authority, networking and anti-cheat rules: [docs/networking.md](docs/networking.md) (read before writing anything networked)
- Addon support (hooks, content, scripts): [docs/addons.md](docs/addons.md)
- Project skills: `.agents/skills/` (`port-from-gmod`, `verify-in-editor`)

## The original source is the spec

- The GMod TTT source is **not committed** (no license to redistribute). Fetch it with
  `pwsh ./scripts/fetch-reference.ps1` (or `scripts/fetch-reference.sh`). It lands in `reference/gmod/`, git-ignored and
  pinned to one commit:
  - `reference/gmod/garrysmod/gamemodes/terrortown/`: TTT itself (`gamemode/`, `entities/`, `content/`, `ttt.fgd`)
  - `reference/gmod/garrysmod/gamemodes/base/`: the base gamemode TTT derives from
- **Read the Lua before porting anything.** Port behaviour, numbers and names faithfully: damage, timings, karma maths,
  convar names and defaults, language keys, hook names, entity names, map keyvalues. If you deviate, say why in a
  comment and in `docs/porting.md`.
- Port the *design*, not Lua idioms. GMod's `NWVar`s, `net.*` messages, `timer.Simple` and global tables become
  components, RPCs, `TimeUntil` and services (see the mapping table in `docs/porting.md`).
- Don't copy original art, sounds or models into `Assets/` without the user's say-so. Their licensing is separate.
  Anything shipped with permission is listed under Licensing in `README.md`, outside the MIT License.

## Working with s&box

- **s&box is not Unity.** Don't guess APIs. Check, in order: existing code here, `Sandbox.Engine.xml` beside the CLI,
  the engine source (https://github.com/Facepunch/sbox-public), Facepunch's scene-system test project
  (https://github.com/Facepunch/sbox-scenestaging), https://sbox.game/llms.txt (append `.md` to any doc URL).
- **Use what the engine ships before building our own.** If an engine component covers ~90% of what TTT needs, use
  it (subclass it, configure it, hook its events) and tune it to match GMod, rather than writing our own. GMod TTT did
  the same: Source's movement and `weapon_base` underneath, TTT rules on top. Examples: `PlayerController`,
  `BaseInventoryComponent`, `BaseCombatWeapon`, `BaseWeaponModel`, `NetworkHelper`, `SpawnPoint`, `Prop`,
  `DamageInfo`, the `Voice` component. Write our own only when the engine's version can't be bent to the original's
  behaviour, and record why in `docs/porting.md`.
- **Drive the editor through `sbox-cli`**: `<engine>/bin/managed/sbox-cli.exe`, where `<engine>` is the
  `FACEPUNCH_ENGINE` user env var or Steam's `steamapps/common/sbox`. Never hard-code that path into project files.
  - Instructions: `sbox-cli --skill sbox-cli`. Run it from the repo root so it attaches to *this* project's editor.
  - Never launch a second editor if one is open.
  - Call `--call` from **bash**; PowerShell mangles the JSON quotes.
- **Verify after every C# change** (skill `verify-in-editor`): wait for `IsCompiling` false, zero errors from
  `compile_status`, then play and read the console. Headless: `pwsh ./scripts/compile-check.ps1 -WarningsAsErrors`.
- Edit scenes and prefabs through the editor tools, not by hand-editing `.scene` / `.prefab` JSON.
- Don't hand-write or hand-edit `.sbproj` structure; change settings through the editor. Never edit generated files
  (`*.csproj`, `*.slnx`, `.sbox/`, `*_c`, `*_d`).
- **Code whitelist:** game code is sandboxed. No `Task.Run`, `Parallel`, `Environment`, reflection outside `TypeLibrary`.
  Errors say "is not allowed when whitelist is enabled".
- **Null-check engine objects with `IsValid()`**, never `?.`, `??` or `!= null`. A destroyed `GameObject` or
  `Component` isn't null.
- **Hotload keeps state:** static fields survive reloads. Don't cache tables in `static readonly`.
- **Enums used by `[Property]`, scenes, prefabs or resources:** never insert, reorder or remove values. Append, or pin
  explicit numbers. Hotload keeps them as integers. (GMod constants like `ROLE_TRAITOR = 1` already pin their numbers:
  keep them.)
- `Scene.GetAllComponents<Component>()` returns nothing; query a concrete type or interface.
- `TimeUntil` / `RealTimeUntil` convert to `true` once the time has **passed**.
- Coordinates: 1 unit = 1 inch, +X forward, +Y left, +Z up, degrees. Same scale as GMod, so ported distances and
  speeds carry over unchanged.

## Code style

- Follow `.editorconfig`: tabs, CRLF, s&box spacing `Foo( a, b )`, `if ( x )`.
- File-scoped namespaces under `TTT` (`TTT.Weapons`, `TTT.UI`), mirroring folders. One public type per file, named
  after the type.
- Early returns, small focused methods, descriptive names. Comment the *why*, and cite the Lua it came from when
  behaviour is subtle (`// karma.lua: KARMA.Hurt`).
- No LINQ in per-frame or per-shot code.
- Composition over inheritance: a weapon is a component plus a `GameResource` definition, not a 1000-line class.
- Tunable numbers live in `GameResource` assets, `[Property]` or `[ConVar]`, never as magic numbers in logic.
- No static singletons. Scene-wide services are `GameObjectSystem<T>` or components found and cached.
- Constants use `UPPER_SNAKE_CASE`.

## Architecture rules (hard)

1. **The host decides; clients ask.** See [docs/networking.md](docs/networking.md). Assume a dedicated server and never
   rely on the host also being a player.
2. **Clients only learn what their player is allowed to know.** Roles, credits, equipment, corpse contents, C4
   locations and traitor buttons are secrets. Nothing secret goes in a `[Sync]` that every client receives.
3. **Familiar names win.** When GMod TTT has a name for something (convar, hook, entity class, language key, role,
   round state), use it. C# casing rules apply (`TTTBeginRound`, `RoundState.Active`); the word stays the same.
4. **Everything an addon might touch is a public extension point**: hooks as interfaces, weapons and equipment as
   resources, roles and language as data. See [docs/addons.md](docs/addons.md).
5. **Every `[ConCmd]` / `[ConVar]` states who may run it** (anyone, admin, cheats, developer). Host-side commands check
   `Rpc.Caller` / the caller's permissions themselves.

## Repo map

```
Code/          game assembly (namespace TTT)
Editor/        editor-only tools
Assets/        scenes, prefabs, resources, materials, sounds
docs/          porting tracker, networking and addon design
scripts/       fetch-reference, compile-check
reference/     (git-ignored) original GMod source, from scripts/fetch-reference.*
.agents/skills project skills; .claude/skills is a symlink to it
```

Planned layout for `Code/` is in [docs/porting.md](docs/porting.md). Grow it there, not ad hoc.

## Agent files

- `AGENTS.md` is the single source of instructions. `CLAUDE.md` only imports it. Don't duplicate rules between them.
- Skills live only in `.agents/skills`. `.claude/skills` is a git symlink to it; never edit through the symlink. On
  Windows, enable Developer Mode and `git config core.symlinks true`.
- Docs change when a rule or decision changes, not with every commit.

## Art, sound and maps

- **Weapons use Facepunch's own s&box content**, referenced by path, never copied. The engine's shared `content`
  addon (`<engine>/addons/content/Assets/weapons/`) has viewmodels (`v_*.vmdl`), world models (`w_*.vmdl`) and sounds
  for the 1911, USP, magnum, MP5, M4A1, M700, shotgun (`spaghellim4`), crowbar, HE grenade and ammo boxes, plus
  first-person arms. Map each TTT weapon to the closest one; record the choice in `docs/porting.md`.
- Facepunch's Sandbox game (`<engine>/addons/sandbox`) shows how those models become working weapons (viewmodel,
  bullet weapon, melee, muzzle flash and tracer prefabs). Its **code is MIT**: adapting it is fine, with the MIT notice
  kept. Some of its **sounds are Envato-licensed and must not be copied** (`THIRD_PARTY_NOTICES`).
- No random Workshop art. Facepunch (`facepunch.*`) cloud assets are fine.
- **Maps** are community TTT maps already on the s&box Workshop. See the Maps section of `docs/porting.md` for which
  ones exist and what they expect from us.

## Beyond vanilla (agreed additions)

The port follows the original directly, with these deliberate additions, built in rather than left to addons:

- **Damage logs**: what GMod servers got from the popular damage-log addons. Host-only data; admins see it
  during the round, everyone after.
- **Admin tools**: kick, ban, slay next round, force role, round restart, karma edit, spectate. Builds on `admin.lua`
  and keeps its command names.
- **Server config compatibility**: every `ttt_*` convar keeps its name and default so GMod server configs carry over.

## Testing

Keep tests few and valuable. A handful of pure-logic tests for maths that's easy to break silently (karma, role
counts, damage falloff, credit awards). No test per feature, no test suite that takes minutes. Bots for playtesting
rounds alone are welcome. Everything else is verified in the editor (`verify-in-editor`).

## Generated assets are placeholders only

Anything an agent creates from scratch that players see or hear (textures, icons, models, sounds) gets a
`_placeholder` suffix and a row in `docs/placeholders.md`, and the user is told it needs a human-made replacement.

## Git

- Work on `main`. Don't commit unless asked; leave changes for the user to review.
- Temporary files (renders, scratch scripts) never go in the repo, ignored or not. Use the system temp folder.
