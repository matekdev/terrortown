namespace TTT.Weapons;

/// <summary>
/// The engine's <see cref="BaseWeaponModel"/> for view and world models, finding its muzzle and shell-eject points
/// from the model's own attachments. Facepunch's weapon models all carry <c>muzzle</c> and <c>eject</c>, so a
/// prefab needs no hand-placed objects for them (the renderer needs Create Attachments on).
/// </summary>
[Title( "TTT Weapon Model" ), Group( "TTT" ), Icon( "precision_manufacturing" )]
public sealed class TTTWeaponModel : BaseWeaponModel
{
	/// <summary>Model attachment used as the muzzle when no muzzle object is set.</summary>
	[Property, Group( "Attachments" )] public string MuzzleAttachment { get; set; } = "muzzle";

	/// <summary>Model attachment used as the shell-eject port when no eject object is set.</summary>
	[Property, Group( "Attachments" )] public string EjectAttachment { get; set; } = "eject";

	protected override void OnStart()
	{
		if ( !Renderer.IsValid() )
			return;

		if ( !MuzzleGameObject.IsValid() && !string.IsNullOrEmpty( MuzzleAttachment ) )
			MuzzleGameObject = Renderer.GetAttachmentObject( MuzzleAttachment );

		if ( !ShellEjectGameObject.IsValid() && !string.IsNullOrEmpty( EjectAttachment ) )
			ShellEjectGameObject = Renderer.GetAttachmentObject( EjectAttachment );
	}
}
