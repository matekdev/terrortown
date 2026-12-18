namespace TTT.Gamemode;

/// <summary>
/// Source's <c>sv_gravity</c>. GMod runs at 600 units/s² and the engine's scenes start at 850, so without this every
/// jump (TTT's jump power of 160), fall and thrown prop would feel heavier than in GMod.
/// </summary>
public sealed class WorldGravity : GameObjectSystem<WorldGravity>
{
	/// <summary>
	/// sv_gravity: world gravity in units/s². Replicated, so only the host or a server admin may change it.
	/// </summary>
	[ConVar( "sv_gravity", ConVarFlags.Replicated, Help = "World gravity in units/s² (Source default 600)" )]
	public static float Gravity { get; set; } = 600f;

	public WorldGravity( Scene scene ) : base( scene )
	{
		Listen( Stage.StartFixedUpdate, 0, Apply, "TTT.WorldGravity" );
	}

	void Apply()
	{
		if ( !Game.IsPlaying || !Scene.PhysicsWorld.IsValid() )
			return;

		var gravity = Vector3.Down * Gravity;
		if ( Scene.PhysicsWorld.Gravity != gravity )
			Scene.PhysicsWorld.Gravity = gravity;
	}
}
