# Porting GMod TTT

The original lives in `reference/gmod/garrysmod/gamemodes/terrortown/` (fetch with `scripts/fetch-reference.*`).
This page has three parts: how GMod concepts map to s&box, the planned code layout, and a tracker with one row per
Lua file. Update a row's **C#** and **Status** when you port it (`todo` → `wip` → `done`, or `skip` with a
reason). Record deliberate deviations under [Deviations](#deviations).

## Concept map

| GMod TTT | s&box | Notes |
|---|---|---|
| Realms: `init.lua` / `sv_*` (server), `cl_*` (client), `*_shd.lua` / `shared.lua` | One assembly. Host-only code checks `Networking.IsHost`. Files named `*.Server.cs` are compiled **only** on dedicated servers and stripped from the client download | A listen-server host is a normal client build (`SERVER` isn't defined), so `*.Server.cs` is an extra layer, never the only guard. See [networking.md](networking.md) |
| `GM:` / `GAMEMODE` hooks, `hook.Add( "TTTBeginRound", ... )` | Interfaces run with `Scene.RunEvent<T>()` (`ITTTRoundEvents.TTTBeginRound()`) | Keep the hook names. Hooks that return a value (`TTTCanOrderEquipment`) become methods any listener can veto. See [addons.md](addons.md) |
| `ROUND_WAIT/PREP/ACTIVE/POST` | `enum RoundState { Wait = 1, Prep = 2, Active = 3, Post = 4 }` | Keep the numbers |
| `ROLE_INNOCENT/TRAITOR/DETECTIVE` | `Role` (0, 1, 2) | Design roles so an addon can add one later (see addons.md) |
| `WIN_*`, `EVENT_*`, `WEAPON_*` (kinds/slots), `KILL_*`, `MUTE_*` | Enums with the same numbers | |
| `ply:IsTraitor()`, `ply:GetRole()`, `ply:IsActiveTraitor()`, `ply:IsSpec()`, `ply:GetCredits()` | Same-named members on the TTT player component | `player_ext_shd.lua` is the list |
| `GetRoundState()`, `GetGlobalFloat( "ttt_round_end" )` | Members of a round `GameObjectSystem` / component, `[Sync( SyncFlags.FromHost )]` | |
| NWVars (`SetNWBool`, `SetNWInt`) | `[Sync( SyncFlags.FromHost )]` on a host-owned value | Only for public info. Secrets go through targeted RPCs |
| `net.Start` / `net.Send( ply )` / `net.Broadcast()` | `[Rpc.Broadcast]` with `Rpc.FilterInclude`, `[Rpc.Owner]` | Set `NetFlags.Reliable` explicitly whenever you pass flags |
| `net.Receive` on the server | `[Rpc.Host]` + validate `Rpc.Caller` | |
| `CreateConVar( "ttt_karma", ... )` | `[ConVar( "ttt_karma" )]` | **Same names and defaults.** Server owners copy their configs over |
| `concommand.Add` | `[ConCmd]` | Same names (`ttt_order_equipment`, `ttt_radio`, ...) |
| `timer.Simple` / `timer.Create` | `TimeUntil` / `TimeSince` fields checked in `OnUpdate`/`OnFixedUpdate`, or async `Task.Delay` | No timer globals |
| SWEP (`weapon_tttbase` + `SWEP.Primary.*`) | Subclass of the engine's `BaseCombatWeapon` + a `GameResource` holding the SWEP table fields (`Kind`, `CanBuy`, `AutoSpawnable`, `Primary.Damage`, ...) | Keep class names (`weapon_ttt_c4`) as resource/prefab names. Viewmodel/world model via `BaseWeaponModel` |
| Player inventory (`ply:GetWeapons()`, `Give`, `StripWeapons`, slots by `Kind`) | Engine `BaseInventoryComponent` | TTT's one-weapon-per-kind rule goes on top |
| Player movement (Source `CMoveData`, `ply:SetRunSpeed`) | Engine `PlayerController` (walk, swim, ladder move modes) | Tune speeds, accel, friction, jump, crouch to GMod's |
| Player spawning (`GM:PlayerSpawn`, `info_player_*`) | Engine `NetworkHelper` + `SpawnPoint` for now | Replaced by TTT's round-driven spawning later |
| ENT (`entities/entities/*`) | Component on a prefab | Keep class names |
| Map entities (`ttt_traitor_button`, `ttt_logic_role`, `info_manipulate`, `ttt_map_settings`, ...) and `ttt.fgd` keyvalues | Components with the same names and properties, usable in Hammer | Mappers should recognise every entity |
| `ent_replace.lua` (CS:S weapon/ammo spawns → TTT) | A map-load pass over spawn markers | Matters if we load GMod/CS maps via mounts |
| `LANG` tables (`lang/*.lua`), `LANG.GetTranslation( "key" )` | s&box localization tables | **Keep the keys** from `lang/english.lua` so translations port mechanically |
| `vgui` / `surface.Draw*` / `draw.*` | Razor panels + SCSS | **Replicate the original UI.** See [ui.md](ui.md) |
| `umsg`/`usermessage` | Same as `net` | |
| `team.*` (TEAM_TERROR, TEAM_SPEC) | A synced spectator flag/state on the player | |
| `ply:SetPos`, `ply:Spectate( OBS_MODE_ROAMING )` | Player controller + a spectator camera component | `propspec.lua` is prop possession |
| Source damage (`DMG_BULLET`, `CTakeDamageInfo`) | Our own `DamageInfo` flow, host-applied | Keep the damage-type names |
| Lag compensation (`ply:LagCompensation( true )`) | Not needed: engine weapons use client hit claims, validated by the host | See networking.md "Shooting" |

## Planned `Code/` layout

Mirrors where things lived in TTT so people can find them. Grow it here first.

```
Code/
  Gamemode/      round flow (init.lua), roles and traitor_state, karma, scoring, gamemsg, admin
  Player/        player_ext / player_ext_shd, player.lua, spectating, propspec, last words
  Corpse/        corpse.lua / corpse_shd.lua, search, DNA
  Weapons/       weapon_tttbase, weapon_tttbasegrenade, one folder per weapon class
  Equipment/     equip_items_shd (body armor, radar, disguiser), credits, the buy flow
  Entities/      entities/entities/* (C4, health station, decoy, radio, projectiles)
  Map/           map entities from ttt.fgd, ent_replace, map settings
  Hooks/         public hook interfaces for addons
  Language/      LANG equivalents
  UI/            Razor: HUD, scoreboard (vgui/sb_*), equipment menu, search, target ID, radio, help, tips, awards
```

## Tracker

Language files (`gamemode/lang/*.lua`, 15 files) and `gamemode/vgui/*.lua` (8 files) are tracked as single rows.
Realm comes from `init.lua`'s `AddCSLuaFile` list.

### gamemode/

| Lua | Lines | Realm | C# | Status |
|---|---|---|---|---|
| `gamemode/admin.lua` | 220 | server | | todo |
| `gamemode/cl_awards.lua` | 778 | client | | todo |
| `gamemode/cl_disguise.lua` | 51 | client | | todo |
| `gamemode/cl_equip.lua` | 669 | client | | todo |
| `gamemode/cl_help.lua` | 292 | client | | todo |
| `gamemode/cl_hud.lua` | 368 | client | `UI/TTTHud.razor`, `UI/InfoPanel.razor` | wip: InfoPaint done; spectator HUD, punch-o-meter, haste timer to come |
| `gamemode/cl_hudpickup.lua` | 193 | client | `UI/PickupHistory.cs`, `UI/PickupHistoryPanel.razor` | wip: tip colour waits for roles |
| `gamemode/cl_init.lua` | 407 | client | | todo |
| `gamemode/cl_keys.lua` | 125 | client | `Player/TTTWeaponSwitch.cs`, `Player/TTTInventory.cs` | wip: slots, wheel, attack-confirm, drop |
| `gamemode/cl_lang.lua` | 401 | client | `Language/Lang.cs` | wip: translations, message styles; no language switching or name params yet |
| `gamemode/cl_msgstack.lua` | 235 | client | `UI/MessageStack.cs`, `UI/MessageStackPanel.razor` | wip: no sound cue (`ttt_cl_msg_soundcue`) |
| `gamemode/cl_popups.lua` | 135 | client | | todo |
| `gamemode/cl_radar.lua` | 314 | client | | todo |
| `gamemode/cl_radio.lua` | 89 | client | | todo |
| `gamemode/cl_scoreboard.lua` | 55 | client | `UI/Scoreboard/TTTScoreboard.razor` | wip |
| `gamemode/cl_scoring.lua` | 621 | client | | todo |
| `gamemode/cl_scoring_events.lua` | 252 | client | | todo |
| `gamemode/cl_search.lua` | 497 | client | | todo |
| `gamemode/cl_targetid.lua` | 357 | client | `UI/TargetIdPanel.razor` | wip: name and health; karma, corpses, disguise, role rings and tags to come |
| `gamemode/cl_tbuttons.lua` | 157 | client | | todo |
| `gamemode/cl_tips.lua` | 281 | client | | todo |
| `gamemode/cl_transfer.lua` | 62 | client | | todo |
| `gamemode/cl_voice.lua` | 717 | client | | todo |
| `gamemode/cl_wepswitch.lua` | 340 | client | `Player/TTTWeaponSwitch.cs`, `UI/WeaponSwitchPanel.razor` | wip: role tip colour waits for roles; `ttt_quickslot`, `lastinv` not yet |
| `gamemode/corpse.lua` | 460 | server | | todo |
| `gamemode/corpse_shd.lua` | 39 | shared | | todo |
| `gamemode/ent_replace.lua` | 680 | server | | todo |
| `gamemode/entity.lua` | 44 | server | | todo |
| `gamemode/equip_items_shd.lua` | 132 | shared | | todo |
| `gamemode/gamemsg.lua` | 383 | server | | todo |
| `gamemode/init.lua` | 960 | server | `Gamemode/TTTRound.cs` | wip: round state for the HUD only, no round loop |
| `gamemode/karma.lua` | 372 | server | | todo |
| `gamemode/lang_shd.lua` | 131 | shared | `Language/Lang.cs` | wip: `LANG.Msg` to all or one player; role filters wait for roles |
| `gamemode/player.lua` | 1145 | server | `Player/TTTPlayer.cs` | wip: damage scaling, death drop; respawn is a stub |
| `gamemode/player_ext.lua` | 356 | server | | todo |
| `gamemode/player_ext_shd.lua` | 246 | shared | | todo |
| `gamemode/propspec.lua` | 146 | server | | todo |
| `gamemode/radar.lua` | 56 | server | | todo |
| `gamemode/radio_shd.lua` | 188 | shared | | todo |
| `gamemode/scoring.lua` | 243 | server | | todo |
| `gamemode/scoring_shd.lua` | 202 | shared | | todo |
| `gamemode/shared.lua` | 254 | shared | | todo |
| `gamemode/traitor_state.lua` | 176 | server | | todo |
| `gamemode/util.lua` | 386 | shared | | todo |
| `gamemode/weaponry.lua` | 516 | server | `Player/TTTInventory.cs` | wip: pickup rules, DropActiveWeapon |
| `gamemode/weaponry_shd.lua` | 31 | shared | | todo |
| `gamemode/lang/*.lua` | | client | `Localization/en/ttt.json` | wip: keys added as they are used |
| `gamemode/vgui/*.lua` | | client | `UI/Scoreboard/` | wip: sb_main, sb_team, sb_row, sb_info tags done; search results card, voice mute and volume, right-click menu, MIA/confirmed groups and role row colours to come |

### Weapons

| Lua | Lines | Realm | C# | Status |
|---|---|---|---|---|
| `entities/weapons/weapon_ttt_beacon.lua` | 217 | shared | | todo |
| `entities/weapons/weapon_ttt_binoculars.lua` | 246 | shared | | todo |
| `entities/weapons/weapon_ttt_c4.lua` | 172 | shared | | todo |
| `entities/weapons/weapon_ttt_confgrenade.lua` | 36 | shared | | todo |
| `entities/weapons/weapon_ttt_cse.lua` | 133 | shared | | todo |
| `entities/weapons/weapon_ttt_decoy.lua` | 188 | shared | | todo |
| `entities/weapons/weapon_ttt_defuser.lua` | 98 | shared | | todo |
| `entities/weapons/weapon_ttt_flaregun.lua` | 208 | shared | | todo |
| `entities/weapons/weapon_ttt_glock.lua` | 42 | shared | | todo |
| `entities/weapons/weapon_ttt_health_station.lua` | 127 | shared | | todo |
| `entities/weapons/weapon_ttt_knife.lua` | 303 | shared | | todo |
| `entities/weapons/weapon_ttt_m16.lua` | 86 | shared | | todo |
| `entities/weapons/weapon_ttt_phammer.lua` | 377 | shared | | todo |
| `entities/weapons/weapon_ttt_push.lua` | 258 | shared | | todo |
| `entities/weapons/weapon_ttt_radio.lua` | 175 | shared | | todo |
| `entities/weapons/weapon_ttt_sipistol.lua` | 63 | shared | | todo |
| `entities/weapons/weapon_ttt_smokegrenade.lua` | 33 | shared | | todo |
| `entities/weapons/weapon_ttt_stungun.lua` | 117 | shared | | todo |
| `entities/weapons/weapon_ttt_teleport.lua` | 340 | shared | | todo |
| `entities/weapons/weapon_ttt_unarmed.lua` | 73 | shared | | todo |
| `entities/weapons/weapon_ttt_wtester.lua` | 798 | shared | | todo |
| `entities/weapons/weapon_tttbase.lua` | 695 | shared | `Weapons/TTTWeapon.cs` | wip: no ironsights or ViewPunch yet |
| `entities/weapons/weapon_tttbasegrenade.lua` | 262 | shared | | todo |
| `entities/weapons/weapon_zm_carry.lua` | 588 | shared | | todo |
| `entities/weapons/weapon_zm_improvised.lua` | 262 | shared | | todo |
| `entities/weapons/weapon_zm_mac10.lua` | 53 | shared | | todo |
| `entities/weapons/weapon_zm_molotov.lua` | 33 | shared | | todo |
| `entities/weapons/weapon_zm_pistol.lua` | 41 | shared | `Assets/weapons/weapon_zm_pistol/` | wip |
| `entities/weapons/weapon_zm_revolver.lua` | 43 | shared | | todo |
| `entities/weapons/weapon_zm_rifle.lua` | 154 | shared | | todo |
| `entities/weapons/weapon_zm_shotgun.lua` | 181 | shared | | todo |
| `entities/weapons/weapon_zm_sledge.lua` | 42 | shared | | todo |

### Entities

| Lua | Lines | Realm | C# | Status |
|---|---|---|---|---|
| `entities/entities/base_ammo_ttt.lua` | 121 | shared | | todo |
| `entities/entities/info_manipulate.lua` | 65 | shared | | todo |
| `entities/entities/item_ammo_357_ttt.lua` | 11 | shared | | todo |
| `entities/entities/item_ammo_pistol_ttt.lua` | 11 | shared | | todo |
| `entities/entities/item_ammo_revolver_ttt.lua` | 18 | shared | | todo |
| `entities/entities/item_ammo_smg1_ttt.lua` | 11 | shared | | todo |
| `entities/entities/item_box_buckshot_ttt.lua` | 11 | shared | | todo |
| `entities/entities/ttt_basegrenade_proj.lua` | 63 | shared | | todo |
| `entities/entities/ttt_beacon.lua` | 103 | shared | | todo |
| `entities/entities/ttt_carry_handler.lua` | 152 | shared | | todo |
| `entities/entities/ttt_confgrenade_proj.lua` | 99 | shared | | todo |
| `entities/entities/ttt_credit_adjust.lua` | 36 | shared | | todo |
| `entities/entities/ttt_cse_proj.lua` | 205 | shared | | todo |
| `entities/entities/ttt_damageowner.lua` | 44 | shared | | todo |
| `entities/entities/ttt_decoy.lua` | 95 | shared | | todo |
| `entities/entities/ttt_filter_role.lua` | 29 | shared | | todo |
| `entities/entities/ttt_firegrenade_proj.lua` | 65 | shared | | todo |
| `entities/entities/ttt_flame.lua` | 222 | shared | | todo |
| `entities/entities/ttt_game_text.lua` | 62 | shared | | todo |
| `entities/entities/ttt_hat_deerstalker.lua` | 142 | shared | | todo |
| `entities/entities/ttt_health_station.lua` | 177 | shared | | todo |
| `entities/entities/ttt_knife_proj.lua` | 204 | shared | | todo |
| `entities/entities/ttt_logic_role.lua` | 41 | shared | | todo |
| `entities/entities/ttt_map_settings.lua` | 68 | shared | | todo |
| `entities/entities/ttt_physhammer.lua` | 173 | shared | | todo |
| `entities/entities/ttt_radio.lua` | 194 | shared | | todo |
| `entities/entities/ttt_random_ammo.lua` | 21 | shared | | todo |
| `entities/entities/ttt_random_weapon.lua` | 50 | shared | | todo |
| `entities/entities/ttt_smokegrenade_proj.lua` | 89 | shared | | todo |
| `entities/entities/ttt_spectator_spawn.lua` | 3 | shared | | todo |
| `entities/entities/ttt_traitor_check.lua` | 43 | shared | | todo |
| `entities/entities/ttt_weapon_check.lua` | 115 | shared | | todo |
| `entities/entities/ttt_win.lua` | 12 | shared | | todo |
| `entities/entities/ttt_c4/cl_init.lua` | 484 | client | | todo |
| `entities/entities/ttt_c4/shared.lua` | 629 | shared | | todo |
| `entities/entities/ttt_traitor_button/init.lua` | 128 | server | | todo |
| `entities/entities/ttt_traitor_button/shared.lua` | 16 | shared | | todo |

### Effects

| Lua | Lines | Realm | C# | Status |
|---|---|---|---|---|
| `entities/effects/crimescene_dummy.lua` | 80 | client | | todo |
| `entities/effects/crimescene_shot.lua` | 44 | client | | todo |
| `entities/effects/pulse_sphere.lua` | 64 | client | | todo |
| `entities/effects/teleport_beamdown.lua` | 95 | client | | todo |
| `entities/effects/teleport_beamup.lua` | 98 | client | | todo |

### Content

| Original | What | Status |
|---|---|---|
| `ttt.fgd` | Map entity definitions | todo |
| `content/maps/*_ttt.txt` | Weapon/ammo spawn scripts for CS:S maps | todo |
| `content/resource/localization/*/ttt.properties` | Translations | todo |
| `content/models`, `materials`, `sound` | Original art and audio. Ask before using | todo |

## Weapon models

Facepunch's own models only (see AGENTS.md, "Art, sound and maps"). Two sources, both referenced, never copied:
the engine's `content` addon (`weapons/<name>/v_*.vmdl`, `w_*.vmdl`, sounds) and the official collection
`facepunch.sboxweapons`, which adds knives, the full grenade set, a molotov, attachments, magazines and casings.
Proposed mapping; confirm each one when the weapon is ported.

| TTT weapon | Facepunch model | Notes |
|---|---|---|
| `weapon_zm_improvised` (crowbar) | `crowbar` | |
| `weapon_zm_pistol` (pistol) | `usp` | Viewmodel from cloud `facepunch.v_usp` (the content addon one has no animgraph) with cloud `facepunch.v_first_person_arms_human`. Needs the camera near plane at 1 (the scene default of 10 clips the hands) |
| `weapon_ttt_glock` | `1911` | |
| `weapon_zm_revolver` (deagle) | `magnum` | |
| `weapon_zm_mac10` | `mp5` | |
| `weapon_ttt_m16` | `m4a1` | |
| `weapon_zm_shotgun` | `benellim4` / `spaghellim4` | |
| `weapon_zm_rifle` (rifle) | `m700` + `sight_ranged` | |
| `weapon_zm_sledge` (H.U.G.E-249) | none | Gap: no LMG |
| `weapon_ttt_sipistol` (silenced pistol) | `usp` + `silencer_9mm` | |
| `weapon_ttt_knife` | `m9bayonet` or `trenchknife` | |
| `weapon_zm_molotov` (incendiary) | `molotov` or `incendiary_grenade` | |
| `weapon_ttt_smokegrenade` | `smoke_grenade` | |
| `weapon_ttt_confgrenade` (discombobulator) | `flash_grenade` | |
| `weapon_ttt_decoy` | `decoy_grenade` | TTT's decoy is a placed radar decoy, not a grenade |
| `weapon_ttt_flaregun`, `_stungun`, `_push`, `_phammer`, `_teleport`, `_binoculars`, `_defuser`, `_wtester`, `_c4`, `_health_station`, `_radio`, `_beacon`, `weapon_zm_carry` | none yet | Gaps. Candidates: `tabletmilitary` (DNA scanner), `flashlight`, `toolgun`, `physgun` (magneto-stick). Placeholders otherwise |
| Ammo (`item_ammo_*_ttt`) | `ammobox9mm`, `ammobox357`, `ammobox12g`, `ammobox45acp` | |

## Maps

Community TTT maps already exist on the s&box Workshop. Found 2026-12-18 with `Package.FindAsync` through the editor:
`thieves.ttt_rooftops` (Rooftops 2026, by the original Rooftops author), `thieves.rooftops` (Rooftops Classic),
`thieves.clue`, `thieves.dolls`, `thieves.skyscraper`, `thieves.innocent_hotel`, `thieves.whitehouse`,
`thieves.community_pool`, `thieves.community_bowling`, `thieves.67thwayv1`, `hammermafia.ttt_nocta`,
`noctric.ginzastation` and more. Maps from 2023 and earlier predate the scene system and probably don't load.

**What they contain.** Most are built against another s&box TTT game, `thieves.terrortown`, and store its
components by type name. Loaded into our game, those become `MissingComponent`s (the engine keeps their JSON).
Measured on both Rooftops maps:

| Kind | Types (namespace `TerrorTown`) |
|---|---|
| Spawns | `RandomWeaponSpawner` (`AmmoToSpawn`), `RandomGrenadeSpawner`, `RandomAmmoSpawner`, `WeaponSpawner` (`WeaponKey`, e.g. `"m24"`), plus the engine's `Sandbox.SpawnPoint` for players |
| Map logic | `FuncDoorRotating`, `FuncButton`, `MapTriggerHurt`, `MapTriggerPush`, `MapTriggerBox`, `MapTriggerObjectSink`, `MapEnableTarget`, `MapLogicCounter`, `MapPropBreakOutput`, `MapExplosionTarget` |
| Gadgets | Ziplines (`PathTrack`, `PathPoint`, `FuncPlayerPathRide`, `FuncMovePath`), `PingPongTable` |

**Plan (GMod did the same with CS:S maps).**

1. Our own map entities are the TTT ones, named after `ttt.fgd` (`ttt_random_weapon`, `ttt_random_ammo`,
   `ttt_traitor_button`, ...).
2. An `ent_replace.lua`-style pass at map load turns known foreign spawn markers (`TerrorTown.Random*Spawner`,
   `TerrorTown.WeaponSpawner`, and `info_player_*` / `SpawnPoint`) into ours, reading their JSON from the
   `MissingComponent`. Foreign weapon keys map to TTT classes in a table.
3. A per-map **arming file**, the port of `content/maps/<map>_ttt.txt`, places weapons and ammo on maps that have no
   spawn markers, or overrides them.
4. Foreign *map logic* (doors, triggers, ziplines) is **deferred to a later phase** (decided 2026-12-18). First we
   convert spawn markers only: those maps load and play, but their doors, traps and ziplines don't work until then.

To inspect a map: in the editor, load it into a throwaway `Scene` with a `MapInstance` (tick it with
`scene.GameTick()` until `IsLoaded`), then walk `scene.GetAllObjects( false )` and read each `MissingComponent`'s
`GetJson()`. Some maps (`thieves.clue`, `hammermafia.ttt_nocta`) didn't resolve by ident and may need a Workshop ID.

## Deviations

Record each intentional difference from GMod TTT: what, why, and where.

| What | Why | Where |
|---|---|---|
| Hit registration is client-side claims validated by the host, not server traces with lag compensation | The engine's `BaseCombatWeapon` ships it; s&box has no lag compensation. Hardened in `OnValidateShotClaim` | `docs/networking.md` "Shooting", weapon base |
| Weapon switching and drop use the engine's input actions (Slot1-9, SlotNext/Prev, Drop on G) instead of GMod's `slotN`, `invnext` and Q (`+menu`) binds | Engine input system; same behaviour | `Player/TTTWeaponSwitch.cs`, `Player/TTTInventory.cs` |
| HUD font is DejaVu Sans, not Tahoma | Tahoma can't be shipped; DejaVu Sans is GMod's own fallback on Linux and is freely licensed. Shipped in `Assets/fonts/` with its licence | `Code/UI/TTTStyle.scss` |
| Strings live in the engine's `Localization/<lang>/ttt.json`, keyed by the `lang/english.lua` keys | Engine localization instead of Lua tables | `Code/Language/Lang.cs` |
| `sv_gravity` sets the scene's physics gravity (600) | Scenes default to 850 | `Code/Gamemode/WorldGravity.cs` |
| A dropped weapon only fails for lack of room when the world is in the way; anything with a rigidbody counts as not-world | Source's `HitWorld` has no direct equivalent | `Player/TTTInventory.cs` |
| Weapon stats are `[Property]` values on the weapon prefab, not a separate `GameResource` | Proof of concept; the concept map's resource design is still open | `Assets/weapons/` |
| Dying respawns at once | Stub until rounds and spectating are ported | `Player/TTTPlayer.cs` |
| `chat_warn` and `chat_plain` language messages show in the message stack (warnings in red) | Chat isn't ported yet | `Code/Language/Lang.cs` |
| The message stack slides at 120 px/s | GMod moves it 2px per frame, which depends on frame rate | `Code/UI/MessageStack.cs` |
| Pickup history notices new weapons and reserve-ammo increases by watching the local inventory | No engine pickup hooks equivalent to `HUDWeaponPickedUp` / `HUDAmmoPickedUp` | `Code/UI/PickupHistory.cs` |
| Scoreboard uses DejaVu Sans for coolvetica | coolvetica isn't ours to ship. The original logo ships with Facepunch's permission (README, Licensing) | `Code/UI/Scoreboard/TTTScoreboard.razor` |
| Scoreboard Karma column is hidden and Score stays 0 | Karma and round scoring aren't ported yet | `Code/UI/Scoreboard/TTTScoreboard.razor` |
| A dead player is listed under Spectators | Stands in for GMod moving the dead to the spectator team until spectating is ported | `Code/UI/Scoreboard/TTTScoreboard.razor` |
