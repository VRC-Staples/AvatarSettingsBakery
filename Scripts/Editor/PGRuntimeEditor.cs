#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Presets;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Cam.PresetGenerator.v2
{
	struct PGPresetUI
	{
		public PGPreset preset;
		public bool foldedOut;
		public Vector2 scrollPos;
	}

	[CustomEditor(typeof(PGRuntime))]
	public class PGRuntimeEditor : Editor
	{

		//readonly String A_PARAMETER_LIST_PATH = $"{Application.dataPath}/!Suki Avatar";
		readonly String A_PARAMETER_LIST_PATH = $"Assets/!Cam/Preset Generator/Presets";

		PGRuntime pgRuntime;

		Dictionary<PGParameter, bool> enabledParams = new Dictionary<PGParameter, bool>();
		Dictionary<PGPreset, PGPresetUI> presetFoldouts = new Dictionary<PGPreset, PGPresetUI>();

		DateTime lastPresetLoadTime = DateTime.Now;

		bool paramsDroppedDown = false;
		string paramSearchString = "";
		Vector2 scrollPos = Vector2.zero;

#if CAM_PGDEFINE_AV3EMULATOR
		public bool IS_EMU_PRESENT = true;
#else
		public bool IS_EMU_PRESENT = false;
#endif

		public void OnEnable()
		{
			pgRuntime = (PGRuntime)target;
			if (EditorApplication.isPlaying) {
				pgRuntime.TryLoadEmu();
			}

			LoadPresetsFromDisk();
		}


		private object InitFoldouts()
		{
			presetFoldouts.Clear();
			foreach (var preset in pgRuntime.presets)
			{
				presetFoldouts.Add(preset, new PGPresetUI()
				{
					preset = preset,
					foldedOut = false,
					scrollPos = Vector2.zero
				});
			}
			return null;
		}

		private void LoadPresetsFromDisk()
		{
			pgRuntime.LoadPresetsFromDisk();
			_ = WaitThenRun(100, InitFoldouts);
		}


		private async Task WaitThenRun(int ms, Func<object> e)
		{
			await Task.Delay(ms);
			e?.Invoke();
		}

		public override void OnInspectorGUI()
		{
			if (EditorApplication.isPlaying && !pgRuntime.IsConnected())
			{
				pgRuntime.TryLoadEmu();
				//_ = WaitThenRun(1000, () => parameters = pgRuntime.GetAllEmuParameters());
			}

			if(EditorApplication.isPlaying && pgRuntime.presets != null && pgRuntime.presets.Count < 1 && lastPresetLoadTime.AddSeconds(5) <= DateTime.Now) {
				Debug.Log("Loading presets from disk...");
				LoadPresetsFromDisk();
				lastPresetLoadTime = DateTime.Now;
			}

			using (new EditorGUILayout.HorizontalScope())
			{
				EditorGUILayout.LabelField("Descriptor", pgRuntime.descriptor != null ? pgRuntime.descriptor.name : "None");

				EditorGUI.BeginChangeCheck();
				var descriptor = EditorGUILayout.ObjectField(pgRuntime.descriptor, typeof(VRCAvatarDescriptor), true) as VRCAvatarDescriptor;
				if (EditorGUI.EndChangeCheck())
				{
					pgRuntime.descriptor = descriptor;
					if (EditorApplication.isPlaying)
					{
						pgRuntime.TryLoadEmu();
					}
				}
			}

			using (new EditorGUI.DisabledGroupScope(true))
			{
				using (new EditorGUILayout.HorizontalScope())
				{

#if CAM_PGDEFINE_AV3EMULATOR
					EditorGUILayout.LabelField("Emulator");
					EditorGUILayout.ObjectField(pgRuntime.emulator, typeof(object), true);
#else
					using (new EditorGUI.DisabledGroupScope(true)) {
						EditorGUILayout.LabelField("No Emulator Found");
						EditorGUILayout.ObjectField(null, typeof(object), true);
					}
#endif
				}

				using (new EditorGUILayout.HorizontalScope())
				{

#if CAM_PGDEFINE_AV3EMULATOR
					EditorGUILayout.LabelField("Runtime");
					EditorGUILayout.ObjectField(pgRuntime.runtime, typeof(object), true);
#else
					using (new EditorGUI.DisabledGroupScope(true))
					{
						EditorGUILayout.LabelField("No Emulator Found");
						EditorGUILayout.ObjectField(null, typeof(object), true);
					}
#endif
				}
			}

			if(GUILayout.Button("load presets from disk")) {
				LoadPresetsFromDisk();
			}

			if (!EditorApplication.isPlaying)
			{
				using (new EditorGUILayout.HorizontalScope())
				{
					EditorGUILayout.HelpBox("Enter play mode to setup your presets:)", MessageType.Info);

					GUIContent playIcon = EditorGUIUtility.IconContent("PlayButton");
					if (GUILayout.Button(playIcon, GUILayout.Height(38), GUILayout.Width(38)))
						EditorApplication.EnterPlaymode();
				}
				//return;
			}

			/*
			using (new EditorGUILayout.HorizontalScope())
			{
				if (parameters.Count == 0)
				{
					EditorGUILayout.HelpBox("No parameters found.", MessageType.Warning);
				}
				else
				{
					EditorGUILayout.HelpBox($"Found {parameters.Count} parameters.", MessageType.Info);
				}
				GUIContent refreshIcon = EditorGUIUtility.IconContent("Refresh");
				if (GUILayout.Button(refreshIcon, GUILayout.Height(38), GUILayout.Width(38))){
					parameters = pgRuntime.GetAllEmuParameters();
					Debug.Log("Loading presets from disk...");
					LoadPresetsFromDisk();
				}
			}
			*/


			if (pgRuntime.presets != null && pgRuntime.presets.Count > 0)
			{
				foreach (var preset in pgRuntime.presets)
				{
					if(preset == null) {
						Debug.LogWarning("Preset is null");
						continue;
					}

					EditorGUILayout.BeginVertical("box");

					PGPresetUI presetUI = presetFoldouts.ContainsKey(preset) ? presetFoldouts[preset] : new PGPresetUI();
					using (new EditorGUILayout.HorizontalScope())
					{
						preset.enabled = EditorGUILayout.Toggle(preset.enabled, GUILayout.Width(30));

						EditorGUI.BeginChangeCheck();
						string presetName = EditorGUILayout.DelayedTextField(preset.name);
						if (EditorGUI.EndChangeCheck() && presetName.Length > 0)
						{
							Undo.RecordObject(preset, "Change Preset Name");
							preset.name = presetName;
							EditorUtility.SetDirty(preset);
						}

						using (new EditorGUI.DisabledGroupScope(!EditorApplication.isPlaying || !IS_EMU_PRESENT)) {
							if (GUILayout.Button("Save to Preset")) {
								SaveEmuStateToPreset(preset);
							} if (GUILayout.Button("Load Preset")) {
								UpdateAndRestartEmu(preset);
								_ = WaitThenRun(150, () => Selection.activeObject = pgRuntime);
							}
						}

						using (new EditorGUI.DisabledGroupScope(preset.parameters == null || preset.parameters.Count < 1)) {
							if (GUILayout.Button(presetUI.foldedOut ? "v" : "<", GUILayout.Width(25))) {
								presetUI.foldedOut = !presetUI.foldedOut;
								presetFoldouts[preset] = presetUI;
							}
						}
					}

					if (presetUI.foldedOut && preset.parameters != null) {
						presetUI.scrollPos = EditorGUILayout.BeginScrollView(presetUI.scrollPos, GUILayout.Height(300));
						EditorGUI.indentLevel++;
						EditorGUILayout.LabelField("Parameters", EditorStyles.boldLabel);
						EditorGUILayout.LabelField("Toggle which parameters you want to save");
						foreach (var p in preset.parameters) {
							using (new EditorGUILayout.HorizontalScope())
							{
								EditorGUI.BeginChangeCheck();
								bool paramEnabled = EditorGUILayout.Toggle(p.enabled, GUILayout.Width(30));
								if(EditorGUI.EndChangeCheck()) {
									Undo.RecordObject(preset, "Change Parameter Enabled");
									p.enabled = paramEnabled;
									EditorUtility.SetDirty(preset);
								}

								Color bgColor = GUI.color;
								GUI.color = p.enabled ? bgColor : Color.gray;
								{
									string paramValue = GetParamValue(p);
									EditorGUILayout.LabelField(paramValue, GUILayout.Width(50));
									EditorGUILayout.LabelField(p.name);
								}
								GUI.color = bgColor;
							}
						}
						EditorGUI.indentLevel--;
						EditorGUILayout.EndScrollView();
					}

					// Store the updated presetUI back to the dictionary
					presetFoldouts[preset] = presetUI;

					EditorGUILayout.EndVertical();
					GUILayout.Space(5);
				}
			} else
			{
				EditorGUILayout.HelpBox("No presets found.", MessageType.Warning);
			}

			if (GUILayout.Button("+"))
			{
				pgRuntime.CreatePreset();
				pgRuntime.LoadPresetsFromDisk();
			}

			GUI.enabled = true;
		}

		string GetParamValue(PGParameter p)
		{
			string paramValue;

			switch (p.valueType)
			{
				case VRCExpressionParameters.ValueType.Bool:
					paramValue = p.value > 0 ? "true" : "false";
					break;
				case VRCExpressionParameters.ValueType.Int:
					paramValue = ((int)p.value).ToString();
					break;
				case VRCExpressionParameters.ValueType.Float:
					paramValue = p.value.ToString("F2"); // Limit float to 2 decimal places  
					break;
				default:
					paramValue = p.value.ToString();
					break;
			}

			return paramValue;
		}

		void SaveEmuStateToPreset(PGPreset preset)
		{
			preset.parameters = pgRuntime.GetAllEmuParameters();
			EditorUtility.SetDirty(preset);
		}

		void UpdateAndRestartEmu(PGPreset preset)
		{
			pgRuntime.ApplyParametersToEmu(preset.parameters);
			pgRuntime.ResetEmuAvatar();
		}
	}
}
#endif