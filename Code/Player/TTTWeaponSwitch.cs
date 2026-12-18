using TTT.Weapons;

namespace TTT.Player;

/// <summary>
/// cl_wepswitch.lua (<c>WSWITCH</c>) and its key binds from cl_keys.lua. Number keys and the wheel open the list and
/// move the selection; releasing attack confirms it. With <c>ttt_weaponswitcher_fast</c> on, a selection
/// confirms at once. Runs only for the local player; the HUD draws it.
/// </summary>
[Title( "TTT Weapon Switch" ), Group( "TTT" ), Icon( "swap_vert" )]
public sealed class TTTWeaponSwitch : Component
{
	/// <summary>
	/// cl_wepswitch.lua: <c>delay</c>, the minimum time between two wheel steps.
	/// </summary>
	const float SWITCH_DELAY = 0.03f;

	/// <summary>
	/// cl_wepswitch.lua: <c>showtime</c>, how long the list stays up without input.
	/// </summary>
	const float SHOW_TIME = 3f;

	/// <summary>
	/// Keep the list on screen until a choice is confirmed. Client setting, anyone.
	/// </summary>
	[ConVar( "ttt_weaponswitcher_stay", ConVarFlags.Saved )]
	public static bool StayOpen { get; set; } = false;

	/// <summary>
	/// Switch as soon as a weapon is selected, without confirming. Client setting, anyone.
	/// </summary>
	[ConVar( "ttt_weaponswitcher_fast", ConVarFlags.Saved )]
	public static bool FastSwitch { get; set; } = false;

	/// <summary>
	/// With fast switching, still show the list. Client setting, anyone.
	/// </summary>
	[ConVar( "ttt_weaponswitcher_displayfast", ConVarFlags.Saved )]
	public static bool DisplayFast { get; set; } = false;

	readonly List<BaseInventoryItem> _weapons = new();
	RealTimeSince _sinceSwitch;
	bool _stay;

	/// <summary>
	/// Is the list on screen?
	/// </summary>
	public bool Show { get; private set; }

	/// <summary>
	/// Index into <see cref="Weapons"/> of the highlighted weapon (0-based; GMod's is 1-based).
	/// </summary>
	public int Selected { get; private set; } = -1;

	/// <summary>
	/// The carried weapons in slot order, as the list shows them.
	/// </summary>
	public IReadOnlyList<BaseInventoryItem> Weapons => _weapons;

	TTTInventory Inventory => GetComponent<TTTInventory>();

	/// <summary>
	/// cl_wepswitch.lua: <c>WSWITCH:PreventAttack</c>. While the list waits for a confirm, attack confirms instead
	/// of firing.
	/// </summary>
	public bool PreventAttack => Show && !FastSwitch;

	protected override void OnUpdate()
	{
		if ( IsProxy )
			return;

		var player = GetComponent<TTTPlayer>();
		if ( !player.IsValid() || !player.IsAlive )
		{
			Disable();
			return;
		}

		ReadInput();
		Think();
	}

	void ReadInput()
	{
		// cl_keys.lua: GM:PlayerBindPress.
		for ( var slot = 1; slot <= 9; slot++ )
		{
			if ( Input.Pressed( $"slot{slot}" ) )
			{
				SelectSlot( slot );
				return;
			}
		}

		if ( Input.Pressed( "slotnext" ) || Input.MouseWheel.y < 0 )
			SelectNext();
		else if ( Input.Pressed( "slotprev" ) || Input.MouseWheel.y > 0 )
			SelectPrev();

		// "+attack" released while the list waits: confirm.
		if ( PreventAttack && Input.Released( "attack1" ) )
			ConfirmSelection();
	}

	/// <summary>
	/// <c>WSWITCH:Think</c>: hide after a period without input.
	/// </summary>
	void Think()
	{
		if ( !Show || _stay )
			return;

		if ( _sinceSwitch > SHOW_TIME )
			Disable();
	}

	/// <summary>
	/// <c>WSWITCH:UpdateWeaponCache</c>: carried weapons, sorted by slot.
	/// </summary>
	public void UpdateWeaponCache()
	{
		_weapons.Clear();

		var inventory = Inventory;
		if ( !inventory.IsValid() )
			return;

		foreach ( var item in inventory.Items )
		{
			if ( item.IsValid() )
				_weapons.Add( item );
		}

		_weapons.Sort( ( a, b ) => a.Slot.CompareTo( b.Slot ) );
	}

	void SetSelected( int index )
	{
		Selected = index;
		UpdateWeaponCache();
	}

	/// <summary>
	/// <c>WSWITCH:SelectNext</c>.
	/// </summary>
	public void SelectNext()
	{
		if ( _sinceSwitch < SWITCH_DELAY )
			return;

		Enable();

		var next = Selected + 1;
		if ( next >= _weapons.Count )
			next = 0;

		DoSelect( next );
		_sinceSwitch = 0;
	}

	/// <summary>
	/// <c>WSWITCH:SelectPrev</c>.
	/// </summary>
	public void SelectPrev()
	{
		if ( _sinceSwitch < SWITCH_DELAY )
			return;

		Enable();

		var prev = Selected - 1;
		if ( prev < 0 )
			prev = _weapons.Count - 1;

		DoSelect( prev );
		_sinceSwitch = 0;
	}

	/// <summary>
	/// <c>WSWITCH:SelectSlot</c>. <paramref name="slot"/> is the key number (1 for slot 0), as in GMod.
	/// </summary>
	public void SelectSlot( int slot )
	{
		Enable();
		UpdateWeaponCache();

		var toSelect = Selected;
		for ( var i = 0; i < _weapons.Count; i++ )
		{
			if ( _weapons[i].Slot == slot - 1 )
			{
				toSelect = i;
				break;
			}
		}

		DoSelect( toSelect );
		_sinceSwitch = 0;
	}

	void DoSelect( int index )
	{
		SetSelected( index );

		if ( FastSwitch )
			ConfirmSelection( DisplayFast );
	}

	/// <summary>
	/// <c>WSWITCH:Enable</c>: show the list, starting on the weapon in hand.
	/// </summary>
	public void Enable()
	{
		if ( !Show )
		{
			Show = true;
			UpdateWeaponCache();

			var active = Inventory.IsValid() ? Inventory.ActiveItem : null;
			var toSelect = 0;
			for ( var i = 0; i < _weapons.Count; i++ )
			{
				if ( _weapons[i] == active )
				{
					toSelect = i;
					break;
				}
			}

			SetSelected( toSelect );
		}

		_stay = StayOpen;
	}

	/// <summary>
	/// <c>WSWITCH:Disable</c>.
	/// </summary>
	public void Disable() => Show = false;

	/// <summary>
	/// <c>WSWITCH:ConfirmSelection</c>: switch to the highlighted weapon.
	/// </summary>
	public void ConfirmSelection( bool keepShowing = false )
	{
		if ( !keepShowing )
			Disable();

		if ( Selected < 0 || Selected >= _weapons.Count )
			return;

		var weapon = _weapons[Selected];
		var inventory = Inventory;
		if ( weapon.IsValid() && inventory.IsValid() && inventory.ActiveItem != weapon )
			inventory.Switch( weapon );
	}
}
