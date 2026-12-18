using TTT.Language;
using TTT.Player;

namespace TTT.UI;

/// <summary>
/// cl_hudpickup.lua: the list of weapons and ammo just picked up, on the right edge of the screen. Client-side;
/// <see cref="PickupHistoryPanel"/> draws it. It watches the local player's inventory and reserve ammo, which is
/// what GMod's <c>HUDWeaponPickedUp</c> and <c>HUDAmmoPickedUp</c> are called for.
/// </summary>
public sealed class PickupHistory : GameObjectSystem<PickupHistory>
{
	/// <summary>
	/// <c>pickup.holdtime</c>, <c>pickup.fadein</c>, <c>pickup.fadeout</c>.
	/// </summary>
	const float HOLD_TIME = 5f;
	const float FADE_IN = 0.04f;
	const float FADE_OUT = 0.3f;

	/// <summary>
	/// pickupclr: the weapon tip in the player's role colour. Roles aren't ported yet, so innocent's.
	/// </summary>
	public static Color WeaponColor => new Color32( 55, 170, 50, 255 );

	/// <summary>
	/// The ammo tip colour.
	/// </summary>
	public static Color AmmoColor => new Color32( 205, 155, 0, 255 );

	public sealed class Item
	{
		public string Name { get; init; }
		public Color Color { get; init; }

		/// <summary>
		/// Ammo count as text, or null for a weapon.
		/// </summary>
		public string Amount { get; set; }

		public float StartTime { get; set; }

		/// <summary>
		/// 0 to 1, updated every frame.
		/// </summary>
		public float Alpha { get; set; }

		public bool IsVisible => Time.Now >= StartTime;
	}

	readonly List<Item> _items = new();
	readonly HashSet<BaseInventoryItem> _knownWeapons = new();
	readonly Dictionary<BaseAmmoResource, int> _knownAmmo = new();
	TTTPlayer _watched;
	float _last;

	/// <summary>
	/// Pickups, oldest first (the order GMod draws them, top down).
	/// </summary>
	public IReadOnlyList<Item> Items => _items;

	public PickupHistory( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 0, Update, "TTT.PickupHistory" );
	}

	/// <summary>
	/// <c>GM:HUDWeaponPickedUp</c>.
	/// </summary>
	public void AddWeapon( BaseInventoryItem weapon )
	{
		if ( !weapon.IsValid() )
			return;

		Add( new Item { Name = Lang.TryTranslation( weapon.DisplayName ).ToUpperInvariant(), Color = WeaponColor } );
	}

	/// <summary>
	/// <c>GM:HUDAmmoPickedUp</c>: ammo of a type already listed adds to that row. The name is the <c>ammo_*</c>
	/// language key from the ammo resource's file name (<c>ammo/pistol.ammo</c> is <c>ammo_pistol</c>).
	/// </summary>
	public void AddAmmo( BaseAmmoResource ammo, int amount )
	{
		if ( ammo is null || amount <= 0 )
			return;

		var key = $"ammo_{ammo.ResourceName}".ToLowerInvariant();
		var name = Lang.TryTranslation( key ).ToUpperInvariant();

		foreach ( var item in _items )
		{
			if ( item.Name != name || item.Amount is null )
				continue;

			item.Amount = (int.Parse( item.Amount ) + amount).ToString();
			item.StartTime = Time.Now - FADE_IN;
			return;
		}

		Add( new Item { Name = name, Color = AmmoColor, Amount = amount.ToString() } );
	}

	void Add( Item item )
	{
		var start = Time.Now;
		if ( _last >= start )
			start = _last + 0.05f;

		item.StartTime = start;
		_items.Add( item );
		_last = start;
	}

	void Update()
	{
		WatchLocalPlayer();

		for ( var i = _items.Count - 1; i >= 0; i-- )
		{
			var item = _items[i];
			if ( !item.IsVisible )
				continue;

			var delta = (item.StartTime + HOLD_TIME - Time.Now) / HOLD_TIME;
			item.Alpha = MessageStack.FadeAlpha( delta, FADE_IN, FADE_OUT );

			if ( delta < FADE_OUT && item.Alpha <= 0f )
				_items.RemoveAt( i );
		}
	}

	/// <summary>
	/// Compares the local player's weapons and reserve ammo with last frame's.
	/// </summary>
	void WatchLocalPlayer()
	{
		var player = FindLocalPlayer();
		if ( player != _watched )
		{
			// A new player object: take what it has as the baseline, don't announce it.
			_watched = player;
			Snapshot( player, announce: false );
			return;
		}

		if ( !player.IsValid() || !player.IsAlive )
		{
			_knownWeapons.Clear();
			_knownAmmo.Clear();
			return;
		}

		Snapshot( player, announce: true );
	}

	void Snapshot( TTTPlayer player, bool announce )
	{
		if ( !player.IsValid() )
		{
			_knownWeapons.Clear();
			_knownAmmo.Clear();
			return;
		}

		var inventory = player.Inventory;

		foreach ( var item in inventory.Items )
		{
			if ( _knownWeapons.Add( item ) && announce )
				AddWeapon( item );
		}

		_knownWeapons.RemoveWhere( x => !x.IsValid() || x.Inventory != inventory );

		foreach ( var item in inventory.Items )
		{
			if ( item is not BaseCombatWeapon weapon || weapon.PrimaryAmmoType is null )
				continue;

			var ammo = weapon.PrimaryAmmoType;
			var count = inventory.GetAmmo( ammo );
			var known = _knownAmmo.GetValueOrDefault( ammo, 0 );

			if ( announce && count > known )
				AddAmmo( ammo, count - known );

			_knownAmmo[ammo] = count;
		}
	}

	TTTPlayer FindLocalPlayer()
	{
		if ( _watched.IsValid() && !_watched.IsProxy )
			return _watched;

		foreach ( var player in Scene.GetAllComponents<TTTPlayer>() )
		{
			if ( !player.IsProxy && player.Network.Owner == Connection.Local )
				return player;
		}

		return null;
	}
}
