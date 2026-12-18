namespace TTT.Gamemode;

/// <summary>
/// The round's public state: GMod's <c>GetRoundState()</c> and the <c>ttt_round_end</c> global. The host writes it
/// and every client reads it. Nothing here is secret.
/// </summary>
/// <remarks>
/// For now this only holds the state the HUD shows. The round loop itself (init.lua: <c>WaitForPlayers</c>,
/// <c>PrepareRound</c>, <c>BeginRound</c>, <c>EndRound</c>) is ported later, and until then the round stays at
/// <see cref="RoundState.Wait"/>, as GMod's does while it waits for players.
/// </remarks>
[Title( "TTT Round" ), Group( "TTT" ), Icon( "timer" )]
public sealed class TTTRound : Component
{
	/// <summary>
	/// <c>GetRoundState()</c>.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public RoundState State { get; set; } = RoundState.Wait;

	/// <summary>
	/// <c>GetGlobalFloat( "ttt_round_end" )</c>: scene time the current phase ends. Scene time follows the host's on
	/// every client, so the same value counts down everywhere.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public float RoundEnd { get; set; }

	/// <summary>
	/// <c>GetGlobalFloat( "ttt_haste_end" )</c>, used when haste mode is on.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public float HasteEnd { get; set; }

	/// <summary>
	/// <c>HasteMode()</c>: the <c>ttt_haste</c> convar as the host had it at round start.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public bool IsHaste { get; set; }

	/// <summary>
	/// Seconds left in the current phase, never negative.
	/// </summary>
	public float TimeLeft => MathF.Max( 0f, RoundEnd - Time.Now );

	/// <summary>
	/// The scene's round, or null when the scene has none.
	/// </summary>
	public static TTTRound Find( Scene scene )
	{
		if ( !scene.IsValid() )
			return null;

		foreach ( var round in scene.GetAllComponents<TTTRound>() )
			return round;

		return null;
	}
}
