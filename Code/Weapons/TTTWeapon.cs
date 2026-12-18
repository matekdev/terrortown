using TTT.Player;

namespace TTT.Weapons;

/// <summary>
/// The base for every TTT weapon: port of <c>weapon_tttbase.lua</c>. GMod's <c>weapon_base</c> underneath is the
/// engine's <see cref="BaseCombatWeapon"/>, which already covers the SWEP basics (clips, reserve ammo on the
/// holder, reload, fire rate, hit claims). This adds TTT's fields and rules on top.
/// </summary>
/// <remarks>
/// SWEP fields that the engine already has keep the engine's property:
/// <c>Primary.Damage</c> = <c>Ballistics.Damage</c>, <c>Primary.NumShots</c> = <c>Ballistics.Pellets</c>,
/// <c>Primary.Delay</c> = <see cref="BaseCombatWeapon.PrimaryDelay"/>,
/// <c>Primary.Automatic</c> = <see cref="BaseCombatWeapon.PrimaryAutomatic"/>,
/// <c>Primary.ClipSize</c> = <see cref="BaseCombatWeapon.ClipMaxSize"/>,
/// <c>Primary.Ammo</c> = <see cref="BaseCombatWeapon.PrimaryAmmoType"/> (whose <c>MaxReserve</c> is <c>Primary.ClipMax</c>),
/// <c>AllowDrop</c> = <see cref="BaseInventoryItem.CanBeDropped"/>, <c>Slot</c> = <see cref="BaseInventoryItem.PreferredSlot"/>,
/// <c>PrintName</c> = <see cref="BaseInventoryItem.DisplayName"/>.
/// </remarks>
[Title( "TTT Weapon" ), Group( "TTT" ), Icon( "sports_martial_arts" )]
public partial class TTTWeapon : BaseCombatWeapon
{
	/// <summary>
	/// Delay after a dry fire before either trigger works again. weapon_tttbase.lua: <c>SWEP:DryFire</c>.
	/// </summary>
	const float DRY_FIRE_DELAY = 0.2f;

	/// <summary>
	/// The GMod class name, e.g. <c>weapon_zm_pistol</c>. Server configs, maps and addons refer to weapons by it.
	/// </summary>
	[Property, Group( "TTT" )] public string ClassName { get; set; }

	/// <summary>
	/// What kind of weapon this is, for carrying limits (<c>SWEP.Kind</c>).
	/// </summary>
	[Property, Group( "TTT" )] public WeaponKind Kind { get; set; } = WeaponKind.None;

	/// <summary>
	/// Can a <c>ttt_random_weapon</c> spawn this (<c>SWEP.AutoSpawnable</c>)? Never for equipment.
	/// </summary>
	[Property, Group( "TTT" )] public bool AutoSpawnable { get; set; }

	/// <summary>
	/// Kills without a death scream (<c>SWEP.IsSilent</c>).
	/// </summary>
	[Property, Group( "TTT" )] public bool IsSilent { get; set; }

	/// <summary>
	/// Damage multiplier for headshots (<c>SWEP.HeadshotMultiplier</c>).
	/// </summary>
	[Property, Group( "TTT" )] public float HeadshotMultiplier { get; set; } = 2.7f;

	/// <summary>
	/// Degrees the shooter's view kicks up per shot (<c>SWEP.Primary.Recoil</c>).
	/// </summary>
	[Property, Group( "TTT" )] public float Recoil { get; set; } = 1.5f;

	/// <summary>
	/// Bullet spread as GMod gives it (<c>SWEP.Primary.Cone</c>): the spread vector of <c>FireBullets</c>, the
	/// tangent of the cone's half-angle.
	/// </summary>
	[Property, Group( "TTT" )] public float Cone { get; set; } = 0.02f;

	/// <summary>
	/// The model shown while this weapon lies in the world. Hidden while someone holds it, when the world model on
	/// their hand shows instead.
	/// </summary>
	[Property, Feature( "WorldModel" )] public GameObject DroppedModel { get; set; }

	/// <summary>
	/// Is this a buyable/equipment weapon? weaponry_shd.lua: <c>WEPS.IsEquipment</c>.
	/// </summary>
	public bool IsEquipment => Kind >= WeaponKind.Equip1;

	// Reserve ammo that left with this weapon when it was dropped, handed to whoever picks it up next.
	// Host only, like the server-side SWEP.StoredAmmo it ports.
	int _storedAmmo;

	/// <summary>
	/// The spread cone in degrees. weapon_tttbase.lua: <c>SWEP:GetPrimaryCone</c>. GMod's cone is the tangent of the
	/// half-angle; the engine wants the full width. TTT spread doesn't bloom while firing, so there's no growth.
	/// </summary>
	public override Vector2 CurrentSpread
	{
		get
		{
			var degrees = 2f * MathX.RadianToDegree( MathF.Atan( Cone ) );
			return new Vector2( degrees, degrees ) * SpreadScale;
		}
	}

	protected override void OnEquipped()
	{
		UpdateDroppedModel();
		base.OnEquipped();
	}

	protected override void OnUpdate()
	{
		UpdateDroppedModel();
		base.OnUpdate();
	}

	// Every peer works this out for itself from the hierarchy, which is networked.
	void UpdateDroppedModel()
	{
		if ( DroppedModel.IsValid() )
			DroppedModel.Enabled = !IsHeld;
	}

	/// <summary>
	/// Bullets pass through the player controller's movement capsule and hit the body's hitboxes, so hitgroups
	/// (headshots, limbs) count like Source's hitboxes did.
	/// </summary>
	protected override SceneTrace BulletTrace( Ray ray, float distance, float radius )
	{
		return base.BulletTrace( ray, distance, radius ).WithoutTags( "playercontroller" );
	}

	public override void PrimaryAttack()
	{
		base.PrimaryAttack();

		KickView();
	}

	/// <summary>
	/// weapon_tttbase.lua: <c>SWEP:ShootBullet</c> pitches the shooter's eyes up by <see cref="Recoil"/>, on the
	/// shooter's own client. GMod's extra <c>ViewPunch</c> isn't ported yet.
	/// </summary>
	void KickView()
	{
		if ( IsProxy )
			return;

		var owner = Owner;
		if ( !owner.IsValid() )
			return;

		var eyes = owner.EyeAngles;
		eyes.pitch -= Recoil;
		owner.EyeAngles = eyes;
	}

	/// <summary>
	/// cl_keys.lua: while the weapon switcher waits for a confirm, attack confirms the choice instead of firing.
	/// </summary>
	protected override bool WantsPrimaryAttack()
	{
		var weaponSwitch = Owner.IsValid() ? Owner.GetComponent<TTTWeaponSwitch>() : null;
		if ( weaponSwitch.IsValid() && weaponSwitch.PreventAttack )
			return false;

		return base.WantsPrimaryAttack();
	}

	/// <summary>
	/// weapon_tttbase.lua: <c>SWEP:DryFire</c> waits a little longer than the engine before the next try, then
	/// reloads (the engine's <see cref="BaseCombatWeapon.AutoReload"/>).
	/// </summary>
	public override void DryFire()
	{
		base.DryFire();

		SetNextFire( DRY_FIRE_DELAY );
	}

	/// <summary>
	/// The engine lets a duplicate weapon donate its ammo and vanish. TTT refuses the pickup instead
	/// (weaponry.lua: <c>GM:PlayerCanPickupWeapon</c>, "Disallow picking up for ammo"). Carrying limits are the
	/// inventory's call, in <see cref="TTTInventory"/>.
	/// </summary>
	protected override bool OnAdding( BaseInventoryComponent inventory ) => true;

	/// <summary>
	/// Hide the pickup from inventories that can't carry it, so touch pickup leaves it alone.
	/// </summary>
	protected override bool OnCanPickup( BaseInventoryComponent inventory )
	{
		if ( inventory is TTTInventory ttt )
			return ttt.CanPickupWeapon( this );

		return true;
	}

	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		base.OnAdded( inventory );

		// weapon_tttbase.lua: SWEP:Equip gives the new owner the ammo that left with the gun. The pool clamps it to
		// the ammo type's MaxReserve, which is Primary.ClipMax.
		if ( _storedAmmo > 0 && PrimaryAmmoType is not null )
			inventory.GiveAmmo( PrimaryAmmoType, _storedAmmo );

		_storedAmmo = 0;
	}

	/// <summary>
	/// Called on the host after this weapon was dropped out of <paramref name="inventory"/>.
	/// weapon_tttbase.lua: <c>SWEP:PreDrop</c>. The holder's reserve of this weapon's ammo goes with it, unless
	/// another weapon they still carry uses the same ammo.
	/// </summary>
	public virtual void OnDroppedFrom( BaseInventoryComponent inventory )
	{
		if ( !UsesAmmo || PrimaryAmmoType is null )
			return;

		foreach ( var item in inventory.Items )
		{
			if ( item is BaseCombatWeapon other && other.PrimaryAmmoType == PrimaryAmmoType )
				return;
		}

		_storedAmmo = inventory.TakeAmmo( PrimaryAmmoType, inventory.GetAmmo( PrimaryAmmoType ) );
	}

	/// <summary>
	/// Drop from in front of the holder's eyes rather than from their feet, where the engine leaves a held item.
	/// </summary>
	protected override bool OnDrop()
	{
		var owner = Owner;
		Transform? eyes = owner.IsValid() ? owner.EyeTransform : null;

		// A held weapon is owned by its holder's client, so on the host it's a proxy and any transform written here
		// would be replaced by the owner's last snapshot (local zero under the player, the world origin once
		// unparented). Take it over before placing it.
		Network.DropOwnership();

		if ( !base.OnDrop() )
			return false;

		if ( eyes is { } view )
		{
			WorldPosition = view.Position + view.Rotation.Forward * TTTInventory.DROP_OFFSET;
			WorldRotation = view.Rotation;
			Transform.ClearInterpolation();
		}

		return true;
	}

	/// <summary>
	/// weapon_tttbase.lua: <c>SWEP:DampenDrop</c>. Weapons dropped on death fall straight down by the body, so
	/// people can find which gun a corpse had.
	/// </summary>
	public void DampenDrop()
	{
		var body = GetComponent<Rigidbody>();
		if ( !body.IsValid() )
			return;

		body.Velocity = Vector3.Down * DAMPENED_DROP_SPEED + body.Velocity * DAMPENED_VELOCITY_KEPT;
		body.AngularVelocity *= DAMPENED_SPIN_KEPT;
	}

	// weapon_tttbase.lua: SWEP:DampenDrop
	const float DAMPENED_DROP_SPEED = 75f;
	const float DAMPENED_VELOCITY_KEPT = 0.001f;
	const float DAMPENED_SPIN_KEPT = 0.01f;
}
