# Addon support

GMod TTT lives on addons: custom weapons, equipment, roles (TTT2), map entities, HUDs, damage logs. A GMod addon
author should find the same extension points here.

## What s&box gives us

Verified against the engine source (https://github.com/Facepunch/sbox-public) and https://sbox.game/dev/doc/getting-started/project-types/addon-project.md
on 2026-12-18. Re-check before relying on any of it.

- An **addon project** (`Type: "addon"`) targets a game by ident (Project Settings → Target Game) and is published to
  the Steam Workshop for that game.
- Addons compile **against the target game's assembly** (`ParentPackage` reference in
  `Project.Compiling.cs`), so addon code can use our public types, implement our interfaces and add components.
- The docs say addons ship **script files (`.csx`) and ActionGraph** rather than compiled C#. Confirm how this applies
  to published addons before designing around compiled addon code.
- **`.csx` scripts are replicated by the host** to clients, including late joiners. Files ending in **`.server.csx`
  stay on the server**. This is GMod's `lua/autorun/` vs `lua/autorun/server/`, which is what addon authors expect.
- Dedicated servers load Workshop addons via `+host_workshop_collection <id>` or `config/workshop.json`. That's the
  equivalent of a GMod server's workshop collection.

## Our extension points

Design every system so an addon can use it without editing our code:

1. **Hooks.** Every GMod TTT hook gets a C# equivalent with the same name, called with `Scene.RunEvent<T>()`. An addon
   implements the interface on any component.
   - Notifications: `TTTBeginRound`, `TTTPrepareRound`, `TTTEndRound`, `TTTBodyFound`, `TTTOrderedEquipment`,
     `TTTFoundDNA`, `TTTKarmaGivePenalty`, `TTTOnCorpseCreated`, `TTTTraitorButtonActivated`, `TTTRadarScan`, ...
   - Vetoes and overrides: `TTTCanOrderEquipment`, `TTTCanSearchCorpse`, `TTTCanIdentifyCorpse`, `TTTCanPickupAmmo`,
     `TTTCanUseTraitorButton`, `TTTCheckForWin`, `TTTPlayerSpeedModifier`, `TTTDelayRoundStartForVote`.
   - UI: `TTTScoreboardColumns`, `TTTScoreGroups`, `TTTEquipmentTabs`, `TTTSettingsTabs`, `TTTBodySearchPopulate`,
     `TTTShowSearchScreen`.
   - Get the full list with `grep -rhoE 'hook\.(Call|Run)\(\s*"[A-Za-z]+"' reference/gmod/garrysmod/gamemodes/terrortown`.
   - Hooks fire on the side they fired on in GMod. Host-side vetoes are authoritative; client-side ones are only UI.
2. **Weapons and equipment as data.** A weapon is a `GameResource` (the SWEP table: `Kind`, `Slot`, `CanBuy`,
   `LimitedStock`, `AutoSpawnable`, `AmmoEnt`, `Primary.*`, `EquipMenuData`, `Icon`) plus a prefab and behaviour
   components. Addons add weapons by shipping a resource + prefab; the buy menu and random spawns discover them.
3. **Roles stay as TTT has them.** Innocent, traitor, detective, with the same constants and the same
   `ply:IsTraitor()`-style helpers. Don't build a role framework the original doesn't have; addons extend roles the way
   GMod addons did, through hooks.
4. **Map entities.** Our `ttt_*` components and their properties match `ttt.fgd`, so maps and map addons work the
   same.
5. **Language.** Addons add keys to the language tables, as GMod addons call `LANG.AddToLanguage`.
6. **Convars.** Addon convars follow the `ttt_` / addon-prefix naming that GMod servers expect.

## Security

Addons a **server** installs run with the same authority as our code on that server. Clients still only receive
what the authority rules allow (see [networking.md](networking.md)), so a client-side script can't read secrets the
host never sent.

## Open questions

- Can a published addon ship compiled C#, or only `.csx` / ActionGraph? Decide the addon API surface after testing.
- Load order and dependencies between addons.
- An example addon (a custom weapon) in this repo, to prove the API.
