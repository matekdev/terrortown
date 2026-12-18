using TTT.UI;

namespace TTT.Language;

/// <summary>
/// The <c>LANG</c> table. Phrases live in <c>Localization/en/ttt.json</c> (one folder per language) under the keys from
/// GMod TTT's <c>lang/english.lua</c>, so translations port across key for key.
/// </summary>
public static class Lang
{
	/// <summary>
	/// cl_lang.lua: <c>LANG.TryTranslation</c>. The phrase for a key, or the text itself when it isn't a key
	/// (weapon names from addons are often plain text).
	/// </summary>
	public static string TryTranslation( string key )
	{
		if ( string.IsNullOrEmpty( key ) )
			return key;

		return Sandbox.Language.GetPhrase( key );
	}

	/// <summary>
	/// cl_lang.lua: <c>LANG.GetParamTranslation</c>. Fills <c>{name}</c> placeholders.
	/// </summary>
	public static string GetParamTranslation( string key, Dictionary<string, object> parameters )
		=> Sandbox.Language.GetPhrase( key, parameters );

	/// <summary>
	/// lang_shd.lua: <c>LANG.Msg( name, params )</c>. Host only: shows a language message to every player, each in
	/// their own language.
	/// </summary>
	public static void Msg( string name, Dictionary<string, object> parameters = null )
	{
		if ( !Networking.IsHost )
			return;

		Flatten( parameters, out var keys, out var values );
		ReceiveMsg( name, keys, values );
	}

	/// <summary>
	/// lang_shd.lua: <c>LANG.Msg( ply, name, params )</c>. Host only: shows a language message to one player.
	/// </summary>
	public static void Msg( Connection to, string name, Dictionary<string, object> parameters = null )
	{
		if ( !Networking.IsHost || to is null )
			return;

		Flatten( parameters, out var keys, out var values );
		using ( Rpc.FilterInclude( to ) )
			ReceiveMsg( name, keys, values );
	}

	/// <summary>
	/// lang_shd.lua: <c>LANG.MsgAll</c>.
	/// </summary>
	public static void MsgAll( string name, Dictionary<string, object> parameters = null ) => Msg( name, parameters );

	static void Flatten( Dictionary<string, object> parameters, out string[] keys, out string[] values )
	{
		var count = parameters?.Count ?? 0;
		keys = new string[count];
		values = new string[count];

		if ( parameters is null )
			return;

		var i = 0;
		foreach ( var (key, value) in parameters )
		{
			keys[i] = key;
			values[i] = value?.ToString() ?? "";
			i++;
		}
	}

	/// <summary>
	/// The <c>TTT_LangMsg</c> net message. Only the host may send it.
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	static void ReceiveMsg( string name, string[] keys, string[] values )
	{
		Dictionary<string, object> parameters = null;
		if ( keys is { Length: > 0 } && values is not null )
		{
			parameters = new Dictionary<string, object>();
			for ( var i = 0; i < keys.Length && i < values.Length; i++ )
				parameters[keys[i]] = values[i];
		}

		ProcessMsg( name, parameters );
	}

	/// <summary>
	/// cl_lang.lua: <c>LANG.ProcessMsg</c>. Translates on this client and shows it in the message's style.
	/// </summary>
	public static void ProcessMsg( string name, Dictionary<string, object> parameters = null )
	{
		var text = parameters is null ? TryTranslation( name ) : GetParamTranslation( name, parameters );
		ShowStyledMsg( text, GetStyle( name ) );
	}

	/// <summary>
	/// cl_lang.lua: <c>LANG.ShowStyledMsg</c>.
	/// </summary>
	public static void ShowStyledMsg( string text, MsgStyle style )
	{
		var stack = Game.ActiveScene.IsValid() ? Game.ActiveScene.GetSystem<MessageStack>() : null;

		switch ( style )
		{
			// "rolecolour": the background takes the player's role colour (cl_lang.lua: bgcolor). Roles aren't
			// ported yet, so this is innocent's.
			case MsgStyle.RoleColour:
				stack?.AddColoredBgMessage( text, new Color32( 0, 50, 0, 200 ) );
				break;

			// "chat_warn" and "chat_plain" go to chat in GMod. Until chat is ported they go to the stack, warnings
			// in red as chat shows them.
			case MsgStyle.ChatWarn:
				stack?.AddColoredMessage( text, Color.Red );
				break;

			default:
				stack?.AddMessage( text );
				break;
		}
	}

	/// <summary>
	/// cl_lang.lua: <c>LANG.GetStyle</c>, from its <c>styledmessages</c> table. Everything else is the default.
	/// </summary>
	public static MsgStyle GetStyle( string name ) => name switch
	{
		"round_traitors_one" or "round_traitors_more" or "buy_no_stock" or "buy_pending" or "buy_received"
			or "xfer_no_recip" or "xfer_no_credits" or "xfer_success" or "xfer_received" or "c4_no_disarm"
			or "tele_failed" or "tele_no_mark" or "tele_marked" or "dna_identify" or "dna_notfound" or "dna_limit"
			or "dna_decayed" or "dna_killer" or "dna_no_killer" or "dna_armed" or "dna_object" or "dna_gone"
			or "credit_det_all" or "credit_tr_all" or "credit_kill" => MsgStyle.RoleColour,

		"body_call" or "disg_turned_on" or "disg_turned_off" or "mute_all" or "mute_off" or "mute_specs"
			or "mute_living" => MsgStyle.ChatPlain,

		"spec_mode_warning" or "radar_not_owned" or "radar_charging" or "drop_no_room" or "body_burning"
			or "tele_no_ground" or "tele_no_crouch" or "tele_no_mark_ground" or "tele_no_mark_crouch"
			or "drop_no_ammo" => MsgStyle.ChatWarn,

		_ => MsgStyle.Default,
	};
}
