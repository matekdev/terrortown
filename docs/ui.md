# UI

**Rule: the UI replicates GMod TTT's.** Same layout, positions, sizes, colours, wording and behaviour, so a GMod
player recognises every screen. It is built in Razor + SCSS, but it should look like the original, not like a
modern reinterpretation. Improvements (scaling, readability at high resolutions) are fine only where they keep the
look, and each one goes in the Deviations table in `docs/porting.md`.

## Sources of truth, in order

1. **The Lua draw code.** It has the exact numbers: positions, sizes, margins, colours, fonts, fade timings. Read the
   file before building a screen and carry its values over (as SCSS variables named after the Lua ones where it
   helps). Cite the Lua in a comment for anything non-obvious.
2. **Reference screenshots** in `docs/ui-reference/` (taken in GMod). The Lua doesn't show what Derma's default skin
   looks like, so use these for panels, buttons, tabs and scrollbars.
3. Language keys from `lang/english.lua` for every string. No hard-coded English.

## Screens

| Screen | Lua |
|---|---|
| HUD (health, ammo, round state, timer, role colour) | `cl_hud.lua` |
| Target ID (name, health status, karma, traitor icon) | `cl_targetid.lua` |
| Message stack (top-right notices) | `cl_msgstack.lua` |
| Weapon switcher | `cl_wepswitch.lua` |
| Pickup history | `cl_hudpickup.lua` |
| Scoreboard | `cl_scoreboard.lua`, `vgui/sb_*.lua` |
| Equipment menu (shop, radar, disguiser, transfer credits) | `cl_equip.lua`, `cl_radar.lua`, `cl_disguise.lua`, `cl_transfer.lua` |
| Body search | `cl_search.lua` |
| Round-end report (summary, events, scores, awards) | `cl_scoring.lua`, `cl_scoring_events.lua`, `cl_awards.lua` |
| Help and settings (F1) | `cl_help.lua` |
| Radio commands | `cl_radio.lua` |
| Traitor buttons overlay | `cl_tbuttons.lua` |
| Voice indicators | `cl_voice.lua` |
| Popups and tips | `cl_popups.lua`, `cl_tips.lua` |
| Shared widgets | `vgui/*.lua` |

## Fonts and icons

- TTT uses Tahoma (`GAMEMODE_DEFAULT_UI_FONT`, DejaVu Sans on Linux). Tahoma is a Microsoft font we can't ship. Pick a
  close, freely licensed match once and use it everywhere; record it under Deviations.
- The original icons (`materials/vgui/ttt/`) are not ours to ship. Until there are replacements, use placeholders
  (see `AGENTS.md`), keeping the same size and position.
