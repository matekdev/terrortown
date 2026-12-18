namespace TTT.Weapons;

/// <summary>
/// What kind of weapon this is. A player carries at most one weapon of each kind.
/// GMod TTT's <c>WEAPON_*</c> constants from shared.lua, with the same numbers (<c>WEAPON_EQUIP</c> is
/// <see cref="Equip1"/>).
/// </summary>
public enum WeaponKind
{
	Unarmed = -1,
	None = 0,
	Melee = 1,
	Pistol = 2,
	Heavy = 3,
	Nade = 4,
	Carry = 5,
	Equip1 = 6,
	Equip2 = 7,
	Role = 8,
}
