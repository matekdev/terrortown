namespace TTT.UI;

/// <summary>
/// cl_msgstack.lua (<c>MSTACK</c>): game messages stacked in the top-right corner, newest on top, each fading out
/// after <see cref="STAY_TIME"/> seconds. Client-side; <see cref="MessageStackPanel"/> draws it. Messages arrive from
/// the host through <see cref="TTT.Language.Lang.Msg(string, Dictionary{string, object})"/>.
/// </summary>
public sealed class MessageStack : GameObjectSystem<MessageStack>
{
	/// <summary>
	/// <c>staytime</c>
	/// </summary>
	public const float STAY_TIME = 12f;

	/// <summary>
	/// <c>max_items</c>: from this many on, older messages fade twice as fast.
	/// </summary>
	public const int MAX_ITEMS = 8;

	/// <summary>
	/// <c>fadein</c> and <c>fadeout</c>, as fractions of <see cref="STAY_TIME"/>.
	/// </summary>
	const float FADE_IN = 0.1f;
	const float FADE_OUT = 0.6f;

	/// <summary>
	/// <c>movespeed</c> is 2 pixels a frame in GMod; this is that at 60 frames a second, so the slide doesn't depend
	/// on frame rate.
	/// </summary>
	const float MOVE_SPEED = 120f;

	/// <summary>
	/// <c>msgcolors.generic_bg</c>
	/// </summary>
	public static Color GenericBackground => new Color32( 0, 0, 0, 200 );

	public sealed class Item
	{
		public string Text { get; init; }
		public Color TextColor { get; init; }
		public Color Background { get; init; }

		/// <summary>
		/// Scene time the message starts showing. Staggered a second apart when several arrive at once.
		/// </summary>
		public float StartTime { get; init; }

		/// <summary>
		/// Vertical slide offset in pixels, from minus the item's height up to 0.
		/// </summary>
		public float MoveY { get; set; }

		/// <summary>
		/// Set once the panel has measured the item and started its slide.
		/// </summary>
		public bool Measured { get; set; }

		/// <summary>
		/// 0 to 1, updated every frame.
		/// </summary>
		public float Alpha { get; set; }

		public bool IsVisible => Time.Now >= StartTime;
	}

	readonly List<Item> _items = new();
	float _last;

	/// <summary>
	/// Messages, newest first.
	/// </summary>
	public IReadOnlyList<Item> Items => _items;

	public MessageStack( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 0, Update, "TTT.MessageStack" );
	}

	/// <summary>
	/// <c>MSTACK:AddMessage</c>. GMod's traitor background colour is never defined, so traitor-only messages look
	/// like the rest; the flag is kept for addons.
	/// </summary>
	public void AddMessage( string text, bool traitorOnly = false ) => AddColoredBgMessage( text, GenericBackground );

	/// <summary>
	/// <c>MSTACK:AddColoredMessage</c>: coloured text on the usual background.
	/// </summary>
	public void AddColoredMessage( string text, Color color ) => Add( text, color, GenericBackground );

	/// <summary>
	/// <c>MSTACK:AddColoredBgMessage</c>: white text on a coloured background.
	/// </summary>
	public void AddColoredBgMessage( string text, Color background ) => Add( text, Color.White, background );

	void Add( string text, Color textColor, Color background )
	{
		if ( string.IsNullOrWhiteSpace( text ) )
			return;

		// "Stagger the fading a bit"
		var start = Time.Now;
		if ( _last > start - 1f )
			start = _last + 1f;

		_items.Insert( 0, new Item { Text = text, TextColor = textColor, Background = background, StartTime = start } );
		_last = start;

		Log.Info( $"TTT:   {text}" );
	}

	void Update()
	{
		for ( var i = _items.Count - 1; i >= 0; i-- )
		{
			var item = _items[i];
			if ( !item.IsVisible )
				continue;

			if ( item.Measured && item.MoveY < 0f )
				item.MoveY = MathF.Min( 0f, item.MoveY + MOVE_SPEED * Time.Delta );

			var delta = (item.StartTime + STAY_TIME - Time.Now) / STAY_TIME;

			// "Hurry up if we have too many" (Lua counts from 1).
			if ( i + 1 >= MAX_ITEMS )
				delta /= 2f;

			item.Alpha = FadeAlpha( delta, FADE_IN, FADE_OUT );

			if ( delta < FADE_OUT && item.Alpha <= 0f )
				_items.RemoveAt( i );
		}
	}

	/// <summary>
	/// The fade both MSTACK and the pickup history use ("from gmod's HUDPickup stuff"). <paramref name="delta"/> is
	/// the fraction of the hold time left.
	/// </summary>
	public static float FadeAlpha( float delta, float fadeIn, float fadeOut )
	{
		if ( delta > 1f - fadeIn )
			return Math.Clamp( (1f - delta) / fadeIn, 0f, 1f );

		if ( delta < fadeOut )
			return Math.Clamp( delta / fadeOut, 0f, 1f );

		return 1f;
	}
}
