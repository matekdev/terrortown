using TTT.Player;

namespace TTT.UI.Scoreboard;

/// <summary>
/// The tags this client has put on other players (GMod keeps them as <c>ply.sb_tag</c> on the client's copy of each
/// player). The scoreboard sets them and target ID shows them. Never networked.
/// </summary>
public sealed class PlayerTags : GameObjectSystem<PlayerTags>
{
	readonly Dictionary<Guid, ScoreTag> _tags = new();

	public PlayerTags( Scene scene ) : base( scene )
	{
	}

	/// <summary>
	/// The tag on a player, or null.
	/// </summary>
	public ScoreTag Get( TTTPlayer player )
	{
		if ( !player.IsValid() )
			return null;

		return _tags.GetValueOrDefault( player.GameObject.Id );
	}

	/// <summary>
	/// Set or clear (null) a player's tag.
	/// </summary>
	public void Set( TTTPlayer player, ScoreTag tag )
	{
		if ( !player.IsValid() )
			return;

		if ( tag is null )
			_tags.Remove( player.GameObject.Id );
		else
			_tags[player.GameObject.Id] = tag;
	}
}
