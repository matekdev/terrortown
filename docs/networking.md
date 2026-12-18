# Networking, authority and anti-cheat

TTT is a social-deduction game: **the most valuable cheat is information**, not aim. Knowing who the traitors are,
where the C4 is, or what a corpse holds wins the round. The rules below stop the typical cheats (ESP, role
reveal, free credits, spawning weapons, editing health) without trying to stop everything. A listen-server host can
always cheat; public play should be on dedicated servers.

## How s&box networking works (what bites us)

- An object **owned** by a connection is simulated by that connection. Unowned networked objects are simulated by
  the host. A player's own pawn is owned by that player.
- A plain `[Sync]` property is written by the **owner**. On a player's pawn that means *the client* writes it. Any
  value the host decides (health, role, credits, karma, armor) must be `[Sync( SyncFlags.FromHost )]`, or live on a
  host-owned object.
- `[Sync]` values go to **every** client. Never sync a secret, even "for the UI".
- RPC attributes: `[Rpc.Host]` (runs on the host), `[Rpc.Owner]`, `[Rpc.Broadcast]` (filter with
  `Rpc.FilterInclude` / `Rpc.FilterExclude`). Passing any `NetFlags` replaces the default `Reliable`, so write
  `NetFlags.HostOnly | NetFlags.Reliable`.
- `NetFlags.HostOnly` on a broadcast means only the host may call it. Use it on every host → clients message.
- `INetworkVisible.IsVisibleToConnection` decides per connection whether a networked object is transmitted. It is
  our tool against ESP.
- s&box has **no lag compensation and no general prediction framework**. For shooting we don't need one: the
  engine's `BaseCombatWeapon` uses client-side hit claims (see [Shooting](#shooting)).
- `*.Server.cs` files are compiled only on dedicated servers (`#if SERVER`) and stripped from the client package.
  A listen-server host doesn't define `SERVER`, so host logic lives in shared files behind `Networking.IsHost`.
  Use `*.Server.cs` for things a client must not even read the code of (anti-cheat heuristics, admin tooling).

## The host owns

Round state and timers, role selection, health, armor, damage and death, karma, credits, equipment purchases and
inventory, weapon pickup, drop and ammo, corpse creation, search and identification, DNA samples, C4 (timer, wires,
defusal), traitor buttons, radar scans, scoring and the end-of-round report, spectator rules, chat and voice routing.

Clients **ask** through `[Rpc.Host]` and the host checks:

1. **Who:** `Rpc.Caller` is the player the action is for, is alive (or spectating, if that's the rule), and has the
   right role.
2. **Whether:** round state, cooldowns, credits, "already bought", the weapon actually in hand.
3. **Where:** range and line of sight from the host's view of the player (using `C4`, searching a body, pressing a
   traitor button, picking up a weapon).
4. **How often:** rate limits per caller.
5. **Sanity:** every incoming float or vector passes `float.IsFinite` first. A NaN fails every comparison, so
   `distance > limit` never rejects one.

## Allowed client authority (and nothing else)

Each exception is documented where it lives.

- **Movement.** Owner-driven via the player controller for responsiveness. The host sanity-checks speed, teleports
  and noclip.
- **Hit registration.** The shooter's client traces its own shots and claims the hits; the host validates each claim
  and applies the damage (see [Shooting](#shooting)).
- **Predicted UI.** E.g. the equipment menu greys an item out while the purchase request is in flight. The host's
  answer wins.

## Shooting

We use the engine's `BaseCombatWeapon` hit claims (decided 2026-12-18, per the "use what the engine ships" rule).
The owning client traces against the world it sees, so no lag compensation is needed, and sends the host one
`ShotClaim` per trigger pull with every pellet that hit. The engine drops malformed claims (NaN, negative damage).
Everything else in a claim is client-reported, so our weapon base overrides `OnValidateShotClaim` and rejects the
impossible:

1. the weapon is deployed, the shooter is alive, and the claim rate fits the fire rate (`ShotClaim.Sequence` plus
   arrival time) and ammo;
2. damage and force match the weapon's own numbers (from `weapon_tttbase.lua` / the SWEP), pellet count matches;
3. each origin is near the shooter's eyes as the host sees them, each hit is within range and has line of sight;
4. reject the impossible, forgive the borderline: latency makes honest claims imprecise.

The host then applies TTT damage (headshot multiplier, karma scaling) and updates karma. GMod traces on the server
with lag compensation instead; this is a deviation, recorded in `docs/porting.md`.

## Information hiding (the anti-ESP rules)

Mirror `traitor_state.lua`, which already does this in GMod:

| Secret | Who may know | How |
|---|---|---|
| A player's role | That player. All traitors see traitors. Everyone sees detectives. Everyone sees a role once the body is identified, and all roles at round end | Targeted RPCs (`SendRoleList` equivalents), not `[Sync]` |
| Credits, owned equipment (armor, radar, disguiser) | The owner (and the host) | `[Rpc.Owner]` / owner-filtered broadcast |
| C4 position and timer, traitor-only entities | Traitors, and others once they find it in the world | `INetworkVisible`, traitor-filtered messages |
| Traitor buttons (`ttt_traitor_button`) | Traitors | Send the list to traitors only |
| Corpse details (role, weapon, time of death, last words, killer DNA) | Whoever searches it (and everyone once identified, as in GMod) | Sent on search, not stored in synced fields |
| Radar positions | The radar owner, at scan time | Sent per scan |
| Traitor chat | Traitors | Host routes the messages |
| Dead chat | Spectators | Host routes the messages |
| Traitor voice, dead voice | Traitors / spectators | The `Voice` component (see below) |
| Disguised player's name | Nobody can see it from target ID | Don't send the name for target ID while disguised |

Player positions are visible to everyone in GMod too. Start there. Culling out-of-sight players via
`INetworkVisible` is a later improvement, not a launch requirement; leave hooks for it.

## Voice

Port `cl_voice.lua` / `GM:PlayerCanHearPlayersVoice` onto a subclass of the engine's `Voice` component
(`Scene/Components/Audio/VoiceComponent.cs`):

- `ExcludeFilter()` runs on the **speaker's** client and decides who gets their audio sent at all (a traitor on team
  voice excludes non-traitors, a spectator excludes the living).
- `ShouldHearVoice( connection )` runs on the **listener's** client and decides whether to play what arrived.
- The host doesn't check either one when it relays voice.

Honest speakers exclude the right people, so a modified client can't eavesdrop on traitor voice. The gap is the
reverse: a modified client of a dead player can skip its own exclusion and talk to the living ("ghosting"). Blocking
that on the listener's side would mean telling living clients who is dead, which is itself a secret in TTT. We accept
that risk; admins handle ghosting as they do in GMod.

## Host migration

If a host leaves a lobby, the new host only gets networked objects and synced values. Anything the host kept in a
plain field (role assignments, karma, credits) is lost unless rebuilt in `INetworkListener.OnBecameHost` or kept in
host-synced state. On a dedicated server this never happens; for lobbies, ending the round on host change is an
acceptable first answer.

## Console commands

Every `[ConCmd]` / `[ConVar]` says who may run it. Host commands check permissions themselves (GMod's
`ply:IsSuperAdmin()` checks in `admin.lua`). Cheat commands require a `sv_cheats`-style host setting.
