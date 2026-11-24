/// <summary> Comportement des caméras de surveillance selon le niveau de difficulté (GDD p. 7). </summary>
public enum ModeCameras
{
	Statiques,
	/// <summary> Les caméras balaient de droite à gauche. </summary>
	Balayage,
	/// <summary> Les caméras visent des angles choisis au hasard. </summary>
	Aleatoires,
}
