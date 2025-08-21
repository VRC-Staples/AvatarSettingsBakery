#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Cam.PresetGenerator.v2
{
	[CustomEditor(typeof(PGPreset))]
	public class PGPresetEditor : Editor
	{
		public override void OnInspectorGUI()
		{
			PGPreset preset = (PGPreset)target;
			if (preset == null)
			{
				EditorGUILayout.LabelField("No preset selected");
				return;
			}

			EditorGUI.BeginChangeCheck();
			string presetName = EditorGUILayout.DelayedTextField("Preset Name", preset.name);
			if (EditorGUI.EndChangeCheck() && presetName.Length > 0)
			{
				Undo.RecordObject(preset, "Change Preset Name");
				preset.name = presetName;
				EditorUtility.SetDirty(preset);
			}
			preset.enabled = EditorGUILayout.Toggle("Enabled", preset.enabled, GUILayout.Width(30));

			if (preset.parameters != null && preset.parameters.Count > 0) {
				foreach (var param in preset.parameters) {
					using (new EditorGUILayout.HorizontalScope()) {
						EditorGUILayout.LabelField(param.name);
						EditorGUILayout.LabelField(param.value.ToString());
					}
				}
			}
			else
			{
				EditorGUILayout.LabelField("No parameters found");
			}
		}
	}
}
#endif