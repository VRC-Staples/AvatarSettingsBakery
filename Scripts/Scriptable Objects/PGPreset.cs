#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Cam.PresetGenerator.v2
{
	[System.Serializable]
	[CreateAssetMenu(fileName = "PGPreset", menuName = "Cam/Preset Generator/PGPreset")]
	public class PGPreset : ScriptableObject
	{
		[SerializeField] public bool enabled;
		[SerializeField] public new string name;
		[SerializeField] public List<PGParameter> parameters;
		[SerializeField] public Texture2D menuIcon;

		//public override bool Equals(object other)
		//{
		//	if (
		//		// this == other ||
		//		other == null ||
		//		!(other is PresetGeneratorPreset otherPreset) ||

		//		// basic checks
		//		enabled != otherPreset.enabled ||
		//		name != otherPreset.name ||


		//		// checks parameters
		//		parameters.Count != otherPreset.parameters.Count
		//	) { return false; }

		//	for (int i = 0; i < parameters.Count; i++)
		//	{
		//		!parameters.TryGetValue(parameters[i], out var value);

		//		if (!parameters[i].Equals(otherPreset.parameters[i]))
		//			return false;
		//	}

		//	return true;
		//}

		//// idk github copilot generated it lol
		//public override int GetHashCode()
		//{
		//	int hash = 17;
		//	hash = hash * 23 + enabled.GetHashCode();
		//	hash = hash * 23 + (name != null ? name.GetHashCode() : 0);
		//	hash = hash * 23 + (parameters != null ? parameters.GetHashCode() : 0);
		//	return hash;
		//}
	}
}
#endif