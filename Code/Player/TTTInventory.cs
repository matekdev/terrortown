using TTT.Weapons;

namespace TTT.Player;

/// <summary>
/// A TTT player's weapons. The engine's <see cref="BaseInventoryComponent"/> is already GMod's model (weapons as
/// children, reserve ammo on the player, <c>SWEP.Slot</c> buckets, touch pickup). This adds TTT's rules from
/// weaponry.lua and player_ext_shd.lua: one weapon per <see cref="WeaponKind"/>, no pickups for ammo, ammo
/// leaving with a dropped gun, and <c>ttt_dropweapon</c>.
/// </summary>
/// <remarks>
/// Set up in the player prefab as Buckets with 8 slots (TTT's <c>SWEP.Slot</c> values run 0 to 7) and Touch pickup.
/// </remarks>
[Title( "TTT Inventory" ), Group( "TTT" ), Icon( "inventory_2" )]
public sealed class TTTInventory : BaseInventoryComponent
{
	/// <summary>
	/// How far in front of the eyes a dropped weapon appears. Half the clearance <see cref="DropActiveWeapon"/> checks.
	/// </summary>
	public const float DROP_OFFSET = 16f;

	/// <summary>
	/// weaponry.lua: <c>DropActiveWeapon</c> refuses when the world is closer than this in front of the eyes.
	/// </summary>
	[Property, Group( "TTT" )] public float DropClearance { get; set; } = 32f;

	TTTPlayer Player => GetComponent<TTTPlayer>();

	/// <summary>
	/// Does the player carry a weapon with this GMod class name? (<c>ply:HasWeapon</c>)
	/// </summary>
	public bool HasWeapon( string className )
	{
		foreach ( var item in Items )
		{
			if ( item is TTTWeapon weapon && weapon.ClassName == className )
				return true;
		}

		return false;
	}

	/// <summary>
	/// Is there room for a weapon of this kind? player_ext_shd.lua: <c>plymeta:CanCarryType</c>.
	/// <paramref name="ignore"/> is a weapon to leave out of the count (one that is being added).
	/// </summary>
	public bool CanCarryType( WeaponKind kind, TTTWeapon ignore = null )
	{
		foreach ( var item in Items )
		{
			if ( item != ignore && item is TTTWeapon weapon && weapon.Kind == kind )
				return false;
		}

		return true;
	}

	/// <summary>
	/// player_ext_shd.lua: <c>plymeta:CanCarryWeapon</c>.
	/// </summary>
	public bool CanCarryWeapon( TTTWeapon weapon ) => CanCarryType( weapon.Kind, weapon );

	/// <summary>
	/// May this player pick the weapon up? weaponry.lua: <c>GM:PlayerCanPickupWeapon</c>.
	/// </summary>
	public bool CanPickupWeapon( TTTWeapon weapon )
	{
		var player = Player;
		if ( !player.IsValid() || !player.IsAlive )
			return false;

		// "Disallow picking up for ammo"
		if ( !string.IsNullOrEmpty( weapon.ClassName ) && HasWeapon( weapon.ClassName ) )
			return false;

		// Not ported yet: a dropped equipment weapon needs +use held to pick up (wep.IsDropped).
		return CanCarryWeapon( weapon );
	}

	protected override bool OnAdding( BaseInventoryItem item, int slot )
	{
		if ( item is TTTWeapon weapon )
			return CanPickupWeapon( weapon );

		return true;
	}

	protected override void OnItemDropped( BaseInventoryItem item )
	{
		if ( item is TTTWeapon weapon )
			weapon.OnDroppedFrom( this );
	}

	/// <summary>
	/// <c>SWEP.AutoSwitchTo</c> is false in weapon_tttbase.lua: picking a gun up doesn't pull it out. The engine
	/// still deploys a pickup into empty hands.
	/// </summary>
	protected override bool ShouldAutoSwitchTo( BaseInventoryItem item ) => false;

	protected override void OnUpdate()
	{
		base.OnUpdate();

		if ( IsProxy )
			return;

		var player = Player;
		if ( !player.IsValid() || !player.IsAlive )
			return;

		// GMod binds this to Q (+menu, cl_keys.lua); here it's the Drop action. Weapon selection is in
		// TTTWeaponSwitch.
		if ( Input.Pressed( "drop" ) )
		{
			DropActiveWeapon();

			// cl_keys.lua: SendWeaponDrop closes the switcher "to avoid inconsistencies".
			var weaponSwitch = GetComponent<TTTWeaponSwitch>();
			if ( weaponSwitch.IsValid() )
				weaponSwitch.Disable();
		}
	}

	/// <summary>
	/// weaponry.lua: <c>DropActiveWeapon</c> (concommand <c>ttt_dropweapon</c>). Drops the weapon in hand, if it
	/// allows that and there's room in front of the player, then leaves the hands empty. Routed through the host.
	/// </summary>
	public void DropActiveWeapon()
	{
		if ( !Networking.IsHost )
		{
			HostDropActiveWeapon();
			return;
		}

		var player = Player;
		if ( !player.IsValid() || !player.IsAlive )
			return;

		if ( ActiveItem is not TTTWeapon weapon || !weapon.CanBeDropped )
			return;

		if ( !HasRoomToDrop( player ) )
		{
			NotifyNoRoomToDrop();
			return;
		}

		Drop( weapon );

		// WEPS.DropNotifiedWeapon switches to weapon_ttt_unarmed so a traitor never pulls out a traitor weapon by
		// accident. Until unarmed is ported, empty hands do the same.
		ForceHolster();
	}

	bool HasRoomToDrop( TTTPlayer player )
	{
		var eyes = player.Controller.EyeTransform;
		var tr = Scene.Trace.Ray( eyes.Position, eyes.Position + eyes.Rotation.Forward * DropClearance )
			.IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "trigger", "playerclip" )
			.Run();

		// Only the world blocks a drop (util.QuickTrace's HitWorld): anything with a rigidbody isn't world.
		if ( !tr.Hit || !tr.GameObject.IsValid() )
			return true;

		return tr.GameObject.Components.GetInAncestorsOrSelf<Rigidbody>().IsValid();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void HostDropActiveWeapon() => DropActiveWeapon();

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void NotifyNoRoomToDrop()
	{
		// lang/english.lua: drop_no_room. Shown in the message stack once cl_msgstack.lua and LANG are ported.
		Log.Info( "You have no room here to drop your weapon!" );
	}

	/// <summary>
	/// player.lua: <c>GM:DoPlayerDeath</c> drops every weapon, dampened so it lands by the body. Weapons that
	/// can't be dropped stay until the player is stripped. Host only.
	/// </summary>
	public void DropAllOnDeath()
	{
		if ( !Networking.IsHost )
			return;

		foreach ( var item in Items )
		{
			if ( item is not TTTWeapon weapon || !weapon.CanBeDropped )
				continue;

			Drop( weapon );

			if ( !weapon.Inventory.IsValid() )
				weapon.DampenDrop();
		}

		ForceHolster();
	}

	/// <summary>
	/// Remove every item. player_ext.lua: <c>plymeta:StripAll</c>. Host only.
	/// </summary>
	public void StripAll()
	{
		if ( !Networking.IsHost )
			return;

		foreach ( var item in Items )
			Remove( item );
	}

	/// <summary>
	/// <c>ttt_dropweapon</c>: drop the weapon in your hands. Anyone may run it; it only ever acts on the caller's
	/// own player, and the host checks the drop.
	/// </summary>
	[ConCmd( "ttt_dropweapon" )]
	static void DropWeaponCommand()
	{
		var inventory = FindLocal();
		if ( inventory.IsValid() )
			inventory.DropActiveWeapon();
	}

	static TTTInventory FindLocal()
	{
		var scene = Game.ActiveScene;
		if ( !scene.IsValid() )
			return null;

		foreach ( var inventory in scene.GetAllComponents<TTTInventory>() )
		{
			if ( !inventory.IsProxy && inventory.Network.Owner == Connection.Local )
				return inventory;
		}

		return null;
	}
}
