namespace TTT.UI.Scoreboard;

/// <summary>
/// sb_info.lua: a scoreboard tag (<c>ply.sb_tag</c>), a private note a player puts on someone else. It lives only on
/// the tagging client.
/// </summary>
public sealed record ScoreTag( string Key, Color Color )
{
	/// <summary>
	/// sb_info.lua: <c>tags</c>, in the order the buttons appear. Built on each call so hotload never keeps a stale list.
	/// </summary>
	public static IReadOnlyList<ScoreTag> All => new[]
	{
		new ScoreTag( "sb_tag_friend", new Color32( 0, 255, 0 ) ),
		new ScoreTag( "sb_tag_susp", new Color32( 200, 200, 0 ) ),
		new ScoreTag( "sb_tag_avoid", new Color32( 255, 150, 0 ) ),
		new ScoreTag( "sb_tag_kill", new Color32( 255, 0, 0 ) ),
		new ScoreTag( "sb_tag_miss", new Color32( 130, 190, 130 ) ),
	};
}
