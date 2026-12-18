namespace TTT.Language;

/// <summary>
/// The <c>LANG</c> table. Phrases live in <c>Localization/en/ttt.json</c> (one folder per language) under the keys from GMod TTT's
/// <c>lang/english.lua</c>, so translations port across key for key.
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
}
