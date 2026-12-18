Trouble in Terrorist Town
=========================
s&box port of the Garry's Mod gamemode
Original gamemode by Bad King Urgrain


Goal: a direct port
===================
This project is a full, direct port of GMod TTT to s&box. Not a remake
"inspired by" it: the same game, with the same rules, numbers and feel.

If you know GMod TTT, you should be able to jump straight in:

* **Players** get the same rounds, roles, karma, equipment and corpse searching.
* **Server owners** get the same convars with the same names and defaults
  (`ttt_karma`, `ttt_roundtime_minutes`, ...), so existing configs carry over.
* **Mappers** get the same map entities and keyvalues from `ttt.fgd`
  (`ttt_traitor_button`, `ttt_logic_role`, `ttt_map_settings`, ...).
* **Addon authors** get the same hooks (`TTTBeginRound`, `TTTCanOrderEquipment`,
  ...) and weapons built the way SWEPs were, so they can make addons and modify
  the mode without learning a new design.

To make that possible the codebase deliberately mirrors the original Lua: the
same names for convars, hooks, entity classes, language keys, roles and round
states, and the same file organisation where it makes sense. Differences come
from the engine, not from taste, and every deliberate deviation is written down.


Use of AI
=========
Most of the code in this port is written with AI coding agents, and that is a
deliberate choice. We are not designing a new game; we are carrying an existing
one over as directly as possible. The original Lua is the spec, and the work is
mostly translating it, file by file, into C# for s&box while keeping its names,
numbers and behaviour. Turning a clear, existing source into another language is
exactly what AI is good at. Every change is still reviewed and tested in the
s&box editor, and the original Lua remains the reference for what is correct.


Status
======
Early work in progress. This is a starter s&box project with the design docs in
place; no gameplay has been ported yet. Every original Lua file has a row in
[docs/porting.md](docs/porting.md), which tracks what is done.


For GMod developers
===================
Where things are, roughly:

| GMod TTT | s&box port |
|---|---|
| Realms (`init.lua`, `cl_*`, `*_shd.lua`) | One C# assembly; host-only code runs on the host, client code on clients |
| `hook.Add( "TTTBeginRound", ... )` | C# interfaces with the same hook names, run as scene events |
| SWEPs (`weapon_tttbase`, `SWEP.Primary.*`) | A weapon component plus a resource holding the SWEP table fields, keeping class names like `weapon_ttt_c4` |
| Entities (`entities/entities/*`) | Components on prefabs, same class names |
| `CreateConVar` / `concommand.Add` | `[ConVar]` / `[ConCmd]` with the same names |
| `LANG` keys (`lang/english.lua`) | Localization tables with the same keys |
| `ROLE_*`, `ROUND_*`, `WIN_*` | Enums with the same values |

More detail:

* [docs/porting.md](docs/porting.md): concept map, planned code layout, per-file tracker
* [docs/addons.md](docs/addons.md): how addons hook into the mode
* [docs/networking.md](docs/networking.md): authority and networking rules


Server authority and cheating
=============================
The host decides everything that matters (damage, roles, credits, equipment,
round flow); clients ask and the host validates. Clients only learn what their
role allows them to know, so roles, C4 locations and corpse contents are not
sitting on every client waiting for an ESP. See
[docs/networking.md](docs/networking.md).


Getting started (contributors)
==============================
1. Install [s&box](https://sbox.game).
2. Clone this repo and open `ttt.sbproj` in the s&box editor.
3. Fetch the original Lua source for reference. It goes into `reference/`,
   which is git-ignored and pinned to one commit:

       pwsh ./scripts/fetch-reference.ps1
       # or
       bash scripts/fetch-reference.sh

4. Read the Lua before porting anything; the original source is the spec.

AI agents should start with [AGENTS.md](AGENTS.md).


Licensing
=========
The code and docs in this repo are released under the [MIT License](LICENSE).

That covers this port only. The original GMod TTT source is not included in this
repo and is not covered by this license. Weapon models and sounds come from
Facepunch's s&box content and are referenced, not copied.

Not covered by the MIT License:

* **Original GMod TTT art**, included with permission from Facepunch. It stays
  under its original terms: you may not reuse it outside this project under
  the MIT License.
  * `Assets/ui/ttt/score_logo.png`: the scoreboard logo, converted from
    `materials/vgui/ttt/score_logo.vtf`
* **DejaVu Sans** (`Assets/fonts/`), under its own free license,
  `Assets/fonts/DejaVuSans-LICENSE.txt`.


Credits
=======
Trouble in Terrorist Town was made by Bad King Urgrain in 2009/2010 for
Garry's Mod, and is maintained by Facepunch as part of Garry's Mod. The
original source is here:
* https://github.com/Facepunch/garrysmod/tree/master/garrysmod/gamemodes/terrortown

This port is not affiliated with or endorsed by Bad King Urgrain.
