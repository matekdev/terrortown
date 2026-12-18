using TTT.Weapons;

namespace TTT.Player;

/// <summary>
/// The TTT side of a player, beside the engine's <see cref="PlayerController"/> (Source's movement in GMod).
/// For now: GMod's movement numbers, health, TTT's damage scaling and a stand-in for death. Grows into
/// player_ext.lua / player_ext_shd.lua (roles, karma, credits, equipment).
/// </summary>
[Title( "TTT Player" ), Group( "TTT" ), Icon( "person" )]
public sealed class TTTPlayer : Component, Component.IDamageable
{
	// player.lua: GM:ScalePlayerDamage
	const float DEFAULT_HEADSHOT_MULTIPLIER = 2f;
	const float LIMB_MULTIPLIER = 0.55f;

	[RequireComponent] public PlayerController Controller { get; set; }
	[RequireComponent] public TTTInventory Inventory { get; set; }
	[RequireComponent] public TTTWeaponSwitch WeaponSwitch { get; set; }

	/// <summary>
	/// Walk, run and max speed. player_ext.lua: <c>plymeta:InitialSpawn</c> sets all three to 220, so sprinting
	/// does nothing in TTT.
	/// </summary>
	[Property, Group( "Movement" )] public float MoveSpeed { get; set; } = 220f;

	/// <summary>
	/// Crouched speed as a fraction of <see cref="MoveSpeed"/> (<c>SetCrouchedWalkSpeed( 0.3 )</c>).
	/// </summary>
	[Property, Group( "Movement" )] public float CrouchedWalkSpeed { get; set; } = 0.3f;

	/// <summary>
	/// Jump take-off speed (<c>SetJumpPower( 160 )</c>). Matches GMod's jump height under <c>sv_gravity 600</c>.
	/// </summary>
	[Property, Group( "Movement" )] public float JumpPower { get; set; } = 160f;

	/// <summary>
	/// Health on spawn. GMod's default player max health.
	/// </summary>
	[Property, Group( "Health" )] public float MaxHealth { get; set; } = 100f;

	/// <summary>
	/// Current health. Public in GMod too: target ID shows everyone's health state. Host-owned.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public float Health { get; set; } = 100f;

	public bool IsAlive => Health > 0f;

	/// <summary>
	/// <c>ply:Frags()</c>: the scoreboard's Score column. TTT awards it at round end (scoring.lua), which isn't
	/// ported yet.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public int Frags { get; set; }

	/// <summary>
	/// <c>ply:Deaths()</c>.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public int Deaths { get; set; }

	/// <summary>
	/// <c>ply:Nick()</c>.
	/// </summary>
	public string Nick => Network.Owner?.DisplayName ?? GameObject.Name;

	protected override void OnStart()
	{
		ApplyMovement();

		if ( Networking.IsHost )
			Health = MaxHealth;
	}

	void ApplyMovement()
	{
		Controller.WalkSpeed = MoveSpeed;
		Controller.RunSpeed = MoveSpeed;
		Controller.DuckedSpeed = MoveSpeed * CrouchedWalkSpeed;
		Controller.JumpSpeed = JumpPower;
	}

	/// <summary>
	/// Host only, from the engine's damage flow (shot claims the host accepted, explosions, ...).
	/// </summary>
	public void OnDamage( in DamageInfo damage )
	{
		if ( !Networking.IsHost || !IsAlive )
			return;

		Health = MathF.Max( 0f, Health - ScalePlayerDamage( damage ) );

		if ( !IsAlive )
			Die( damage );
	}

	/// <summary>
	/// player.lua: <c>GM:ScalePlayerDamage</c>. Headshots use the weapon's multiplier, limbs take 0.55. The hit
	/// hitbox arrives as damage tags (<c>head</c>, <c>arm</c>, <c>hand</c>, <c>leg</c> on the citizen model).
	/// Not ported yet: body armor and the x2 for fall, explosion and direct damage.
	/// </summary>
	static float ScalePlayerDamage( in DamageInfo damage )
	{
		var amount = damage.Damage;
		var tags = damage.Tags;

		if ( tags.Has( "head" ) )
			return amount * HeadshotMultiplier( damage.Weapon );

		if ( tags.Has( "arm" ) || tags.Has( "hand" ) || tags.Has( "leg" ) )
			return amount * LIMB_MULTIPLIER;

		return amount;
	}

	static float HeadshotMultiplier( GameObject weaponObject )
	{
		if ( !weaponObject.IsValid() )
			return DEFAULT_HEADSHOT_MULTIPLIER;

		var weapon = weaponObject.GetComponent<TTTWeapon>();
		return weapon.IsValid() ? weapon.HeadshotMultiplier : DEFAULT_HEADSHOT_MULTIPLIER;
	}

	void Die( in DamageInfo damage )
	{
		Deaths++;

		var attacker = damage.Attacker.IsValid() ? damage.Attacker.Name : "the world";
		Log.Info( $"{GameObject.Name} was killed by {attacker}" );

		Inventory.DropAllOnDeath();

		// Stand-in until rounds, corpses and spectating exist (init.lua, corpse.lua, player.lua). In GMod the dead
		// become spectators and wait for the next round; here they come straight back.
		Respawn();
	}

	/// <summary>
	/// Back to full health with no weapons, at a random spawn point. player_ext.lua: <c>plymeta:SpawnForRound</c>
	/// strips and respawns. Host only.
	/// </summary>
	public void Respawn()
	{
		if ( !Networking.IsHost )
			return;

		Inventory.StripAll();
		Health = MaxHealth;

		var spawn = PickSpawnPoint();
		MoveToSpawn( spawn.Position, spawn.Rotation.Angles().WithPitch( 0f ).WithRoll( 0f ) );
	}

	Transform PickSpawnPoint()
	{
		var points = Scene.GetAllComponents<SpawnPoint>().ToList();
		if ( points.Count == 0 )
			return WorldTransform;

		return Game.Random.FromList( points ).WorldTransform;
	}

	// The owner simulates its own movement, so the owner has to do the teleport.
	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void MoveToSpawn( Vector3 position, Angles eyes )
	{
		WorldPosition = position;
		Controller.EyeAngles = eyes;
		Controller.Body.Velocity = Vector3.Zero;
		Transform.ClearInterpolation();
	}
}
