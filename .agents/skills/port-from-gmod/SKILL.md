---
name: port-from-gmod
description: Port a piece of the original GMod TTT (a Lua file, weapon, entity, hook or system) to this s&box project faithfully. Use when asked to port, implement or recreate anything that exists in GMod TTT (rounds, karma, a weapon like weapon_ttt_c4, corpse search, the scoreboard, a map entity, a convar or hook).
---

# Port from GMod TTT

## 0. Have the source
`reference/gmod/garrysmod/gamemodes/terrortown/` must exist. If not, run `pwsh ./scripts/fetch-reference.ps1`
(or `bash scripts/fetch-reference.sh`). Never port from memory of TTT: read the Lua.

## 1. Read everything it touches
1. Find the file(s) in the tracker in `docs/porting.md` and note the realm (server / client / shared).
2. Read the whole Lua file, not a grep excerpt.
3. Follow what it uses: globals from `shared.lua` / `util.lua`, player helpers in `player_ext_shd.lua`, the
   `net.*` messages and their receiver on the other realm, convars, `hook.Call`s, language keys, and the base class
   (`weapon_tttbase.lua`, `base_ammo_ttt.lua`, the base gamemode in `reference/gmod/garrysmod/gamemodes/base/`).
4. List for yourself: state, who owns it, what crosses the network (to whom), convars, hooks fired, text shown.

## 2. Design the s&box version
- Use the concept map in `docs/porting.md`. Reuse systems that already exist in `Code/` before adding new ones.
- Decide authority with `docs/networking.md`: what the host owns, what clients ask for, what is secret and who may
  receive it. A `net.Send( ply )` in the Lua usually means the data is a secret: keep it targeted.
- Keep names: convars and defaults, hook names, entity class names, language keys, enum values.
- Turn hooks the Lua *fires* into hook interfaces (`docs/addons.md`). Turn SWEP / ENT tables into a `GameResource` +
  prefab + components.
- Check engine APIs before using them (`Sandbox.Engine.xml`, https://github.com/Facepunch/sbox-public,
  https://github.com/Facepunch/sbox-scenestaging, https://sbox.game/llms.txt).
- If the work is large (a whole system), share the plan with the user before writing it.

## 3. Write it
Follow `AGENTS.md` code style. Cite the Lua for non-obvious behaviour (`// karma.lua: KARMA.Hurt`). Put tunables in
convars, `[Property]` or resources with the original defaults.

## 4. Verify
Run the `verify-in-editor` skill. For anything networked, test with a second client and check that each side only
knows what it should (e.g. an innocent client can't see traitor roles in any synced value).

## 5. Record
- Update the file's row in `docs/porting.md`: C# location and status.
- Add any intentional difference to the Deviations table, with the reason.
- In your summary, list what was ported, what was left out, and anything not verified.
