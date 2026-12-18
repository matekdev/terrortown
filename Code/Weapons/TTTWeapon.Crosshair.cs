namespace TTT.Weapons;

public partial class TTTWeapon
{
	// Client settings from weapon_tttbase.lua, same names and defaults. Anyone may set them; they only change
	// their own crosshair. Colour and outline settings aren't ported yet.

	/// <summary>ttt_disable_crosshair: hide the crosshair. Client setting, anyone.</summary>
	[ConVar( "ttt_disable_crosshair", ConVarFlags.Saved )] public static bool DisableCrosshair { get; set; } = false;

	/// <summary>ttt_crosshair_size: crosshair line length scale. Client setting, anyone.</summary>
	[ConVar( "ttt_crosshair_size", ConVarFlags.Saved )] public static float CrosshairSize { get; set; } = 1f;

	/// <summary>ttt_crosshair_brightness: crosshair colour brightness. Client setting, anyone.</summary>
	[ConVar( "ttt_crosshair_brightness", ConVarFlags.Saved )] public static float CrosshairBrightness { get; set; } = 1f;

	/// <summary>ttt_crosshair_opacity: crosshair alpha. Client setting, anyone.</summary>
	[ConVar( "ttt_crosshair_opacity", ConVarFlags.Saved )] public static float CrosshairOpacity { get; set; } = 1f;

	/// <summary>ttt_crosshair_thickness: crosshair line thickness in pixels. Client setting, anyone.</summary>
	[ConVar( "ttt_crosshair_thickness", ConVarFlags.Saved )] public static int CrosshairThickness { get; set; } = 1;

	// weapon_tttbase.lua: SWEP:DrawHUD
	const float CROSSHAIR_MIN_SCALE = 0.2f;
	const float CROSSHAIR_CONE_SCALE = 10f;
	const float CROSSHAIR_RECOVERY_RATE = 5f;
	const float CROSSHAIR_GAP = 20f;
	const float CROSSHAIR_LENGTH = 25f;

	/// <summary>
	/// weapon_tttbase.lua: <c>SWEP:DrawHUD</c>. Four lines around the centre, spread by the weapon's cone and pushed
	/// out for a moment after each shot. Green for now; traitors get red once roles exist.
	/// </summary>
	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( DisableCrosshair )
			return;

		var x = MathF.Floor( center.x );
		var y = MathF.Floor( center.y );

		var scale = MathF.Max( CROSSHAIR_MIN_SCALE, CROSSHAIR_CONE_SCALE * Cone );
		scale *= 2f - Math.Clamp( TimeSinceShoot * CROSSHAIR_RECOVERY_RATE, 0f, 1f );

		var gap = MathF.Floor( CROSSHAIR_GAP * scale );
		var length = MathF.Floor( gap + CROSSHAIR_LENGTH * CrosshairSize * scale );

		// GMod draws thickness 1 as lines and thicker as rects. Rects cover both here.
		var thickness = Math.Max( 1, CrosshairThickness );
		var offset = MathF.Floor( thickness / 2f );
		gap += offset;
		length += offset;

		var oddOffset = thickness > 1 ? thickness % 2 : 1;
		var rectLength = length - gap;
		gap += oddOffset;

		painter.Fill = new Color( 0f, CrosshairBrightness, 0f, CrosshairOpacity );
		painter.Rect( new Rect( x - length, y - offset, rectLength, thickness ), default );
		painter.Rect( new Rect( x + gap, y - offset, rectLength, thickness ), default );
		painter.Rect( new Rect( x - offset, y - length, thickness, rectLength ), default );
		painter.Rect( new Rect( x - offset, y + gap, thickness, rectLength ), default );
	}
}
