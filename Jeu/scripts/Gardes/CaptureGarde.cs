using Godot;

/// <summary>
/// Zone de capture du garde (GDD p. 9) : un voleur touché est immobilisé 5 s chez les deux joueurs
/// et garde tout son inventaire. Ce garde ne peut pas le capturer de nouveau avant 5 s après sa
/// libération, pour qu'il ne reste pas bloqué. Hôte seulement : il valide la capture (GDD p. 10).
/// </summary>
public partial class CaptureGarde : Area3D
{
	/// <summary> GDD p. 9 : un voleur capturé est immobilisé 5 secondes (s). </summary>
	[Export] public double DureeImmobilisation { get; set; } = 5.0;

	/// <summary> Après la libération d'un voleur capturé, temps pendant lequel ce garde l'ignore (s). </summary>
	[Export] public double DelaiNouvelleCapture { get; set; } = 5.0;

	private readonly DelaisGrace _delaisGrace = new();

	/// <summary> Un voleur sorti, déjà immobilisé ou capturé récemment n'intéresse pas le garde. </summary>
	public bool EstCapturable(Joueur voleur) =>
		IsInstanceValid(voleur)
		&& voleur.EstEnJeu
		&& !voleur.Immobilisation.EstActive
		&& !_delaisGrace.EstProtege(voleur);

	/// <returns> Vrai si un voleur touché vient d'être capturé. </returns>
	public bool CapturerVoleurTouche()
	{
		foreach (Node3D corps in GetOverlappingBodies())
		{
			if (corps is not Joueur voleur || !EstCapturable(voleur))
				continue;

			if (voleur.Immobilisation.ImmobiliserPourTous(DureeImmobilisation, CauseImmobilisation.Garde))
			{
				_delaisGrace.Proteger(voleur, DureeImmobilisation + DelaiNouvelleCapture);
				return true;
			}
		}

		return false;
	}
}
