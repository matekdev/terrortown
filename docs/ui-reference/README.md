# UI reference screenshots

Screenshots of GMod TTT, used as the visual reference for `docs/ui.md`. Name them after the screen and the Lua file,
e.g. `hud_cl_hud.png`, `equipment_traitor_cl_equip.png`, `search_cl_search.png`, `report_summary_cl_scoring.png`.
Take them at 1920x1080 with default settings.

Crops sit in this folder; the uncropped 1920x1080 frames they came from are in `full/` (for positions relative to the
screen edges). Frames below were grabbed from a 1080p recording of a 4-player round (1 traitor vs bots),
2026-12-18. Video compression softens edges a little: take exact numbers from the Lua.

| File | Screen | Lua |
|---|---|---|
| `hud_round_over_cl_hud.png`, `hud_preparing_cl_hud.png`, `hud_traitor_cl_hud.png` | Bottom-left HUD: round state / role, timer, haste mode, health, ammo | `cl_hud.lua` |
| `scoreboard_cl_scoreboard.png` | Scoreboard (Terrorists, Missing In Action groups) | `cl_scoreboard.lua`, `vgui/sb_*.lua` |
| `msgstack_cl_msgstack.png`, `msgstack_fade_cl_msgstack.png` | Top-right message stack, traitor (red) and normal messages, fading | `cl_msgstack.lua` |
| `pickup_cl_hudpickup.png` | Pickup history (weapon, ammo with count) | `cl_hudpickup.lua` |
| `wepswitch_cl_wepswitch.png` | Weapon switcher, selected slot highlighted | `cl_wepswitch.lua` |
| `popup_traitor_cl_popups.png` | Round-start role popup (traitor, alone) | `cl_popups.lua` |
| `equipment_traitor_cl_equip.png` | Traitor equipment menu, Order Equipment tab | `cl_equip.lua` |
| `equipment_transfer_cl_transfer.png` | Equipment menu, Transfer tab | `cl_transfer.lua` |
| `report_highlights_cl_scoring.png`, `report_events_cl_scoring.png`, `report_scores_cl_scoring.png` | Round report tabs | `cl_scoring.lua`, `cl_scoring_events.lua` |

## Still missing

Target ID, body search, help/settings (F1), radio commands, traitor buttons overlay, voice indicators, tips, the
innocent and detective HUD, detective equipment menu, radar and disguiser tabs, spectator HUD, awards in the
Highlights tab (need kills between players), and the scoreboard with Confirmed Dead / Spectator groups.
