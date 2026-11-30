using Godot;

/// <summary>
/// Indicateur du HUD affiché pendant une immobilisation (GDD p. 10), avec le temps restant.
/// Les signaux de <see cref="Immobilisation"/> l'affichent et le cachent ; seul le décompte est
/// rafraîchi à chaque image, et seulement pendant l'immobilisation.
/// </summary>
public partial class IndicateurImmobilisation : Control
{
	[ExportGroup("Composants")]
	[Export] public Label TempsRestant { get; set; } = null!;
	[Export] public ProgressBar Barre { get; set; } = null!;

	private Immobilisation? _immobilisation;

	public override void _Ready() => Arreter();

	public override void _ExitTree()
	{
		if (_immobilisation == null || !IsInstanceValid(_immobilisation))
			return;

		_immobilisation.Debutee -= SurDebutee;
		_immobilisation.Terminee -= Arreter;
	}

	public override void _Process(double delta)
	{
		// Le voleur peut disparaître pendant l'immobilisation (adversaire déconnecté, retour au menu).
		if (_immobilisation == null || !IsInstanceValid(_immobilisation))
		{
			Arreter();
			return;
		}

		double reste = _immobilisation.TempsRestant;
		TempsRestant.Text = $"{reste:0.0} s";
		Barre.Value = reste;
	}

	/// <summary> Appelé par <see cref="InterfacePartie"/> quand le voleur local entre en jeu. </summary>
	public void Lier(Immobilisation immobilisation)
	{
		_immobilisation = immobilisation;
		immobilisation.Debutee += SurDebutee;
		immobilisation.Terminee += Arreter;
	}

	private void SurDebutee(double duree, CauseImmobilisation cause)
	{
		Barre.MaxValue = duree;
		Show();
		SetProcess(true);
	}

	private void Arreter()
	{
		Hide();
		SetProcess(false);
	}
}
