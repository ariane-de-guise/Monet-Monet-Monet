using Godot;

/// <summary>
/// Sons du garde (cours 6) : quand il commence une poursuite, l'alerte est entendue par les deux joueurs. Reçoit le
/// signal <c>EtatChange</c> du garde (connexion dans <c>garde.tscn</c>), émis chez les deux joueurs, et demande le son
/// à <see cref="GestionnaireAudio"/>.
/// </summary>
public partial class SonsGarde : Node
{
	[ExportGroup("Sons")]
	[Export] public SignalSonore? Alerte { get; set; }

	public void SurEtatChange(EtatGarde nouvelEtat)
	{
		if (nouvelEtat == EtatGarde.Poursuite)
			GestionnaireAudio.Instance.JouerEffet(Alerte);
	}
}
