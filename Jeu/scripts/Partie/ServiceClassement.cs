using System.Text.Json;
using Godot;

/// <summary>
/// Écrit et lit le classement sur le disque, en JSON dans user:// (cours 4, SaveService). Ne connaît
/// que le fichier et son format ; <see cref="Classement"/> décide quand sauvegarder.
/// </summary>
public static class ServiceClassement
{
	private const string CheminFichier = "user://classement.json";

	public static Error Sauvegarder(DonneesClassement donnees)
	{
		using FileAccess fichier = FileAccess.Open(CheminFichier, FileAccess.ModeFlags.Write);
		if (fichier == null)
			return FileAccess.GetOpenError();

		fichier.StoreString(JsonSerializer.Serialize(donnees));
		return Error.Ok;
	}

	/// <returns> Les données du fichier, ou <c>null</c> s'il n'existe pas encore. </returns>
	/// <exception cref="JsonException"> Le fichier n'est pas un classement valide. </exception>
	public static DonneesClassement? Charger()
	{
		if (!FileAccess.FileExists(CheminFichier))
			return null;

		using FileAccess fichier = FileAccess.Open(CheminFichier, FileAccess.ModeFlags.Read);
		return JsonSerializer.Deserialize<DonneesClassement>(fichier.GetAsText());
	}
}
