#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

#if CAM_PGDEFINE_AV3EMULATOR
using Lyuma.Av3Emulator.Runtime;
using static Lyuma.Av3Emulator.Runtime.LyumaAv3Runtime;
#endif

namespace Cam.PresetGenerator.v2
{
	[System.Serializable]
	public class PGParameter
	{
		[SerializeField] public string name;
		[SerializeField] public float value;
		[SerializeField] public bool enabled = true;
		[SerializeField] public VRCExpressionParameters.ValueType valueType;

		public PGParameter(VRCExpressionParameters.Parameter p)
		{
			this.name = p.name;
			this.value = p.defaultValue;
			this.valueType = p.valueType;
		}


#if CAM_PGDEFINE_AV3EMULATOR
		public PGParameter(LyumaAv3Runtime.BoolParam bp)
		{
			name = bp.name;
			value = bp.value ? 1f : 0f;
			valueType = VRCExpressionParameters.ValueType.Bool;
		}

		public PGParameter(LyumaAv3Runtime.FloatParam bp)
		{
			name = bp.name;
			value = bp.value;
			valueType = VRCExpressionParameters.ValueType.Float;
		}

		public PGParameter(LyumaAv3Runtime.IntParam bp)
		{
			name = bp.name;
			value = bp.value;
			valueType = VRCExpressionParameters.ValueType.Int;
		}
#else
#endif

		public VRCExpressionParameters.Parameter ToVRCParam()
		{
			VRCExpressionParameters.Parameter param = new VRCExpressionParameters.Parameter()
			{
				defaultValue = this.value,
				name = this.name,
				valueType = this.valueType,
			};

			return param;
		}
	}

	public class PGRuntime : MonoBehaviour
	{

		readonly String A_PARAMETER_LIST_PATH = $"Assets/!Cam/Preset Generator/Presets";

		public VRCAvatarDescriptor descriptor;
		public bool enabled = true;

#if CAM_PGDEFINE_AV3EMULATOR
		[HideInInspector] public LyumaAv3Runtime runtime;
		[HideInInspector] public LyumaAv3Emulator emulator;
#endif
		[HideInInspector] public List<PGPreset> presets = new List<PGPreset>();
		private void OnEnable() {
		}


		public void LoadPresetsFromDisk()
		{
			presets.Clear();

			//var loadedAssets = AssetDatabase.LoadAllAssetsAtPath(A_PARAMETER_LIST_PATH);
			string[] loadedAsstes = AssetDatabase.FindAssets("", new[] { A_PARAMETER_LIST_PATH });
			//Debug.Log(loadedAssets.Length + " assets loaded from " + A_PARAMETER_LIST_PATH);	
			foreach (var item in loadedAsstes)
			{
				//Debug.Log(item);
				var assetPath = AssetDatabase.GUIDToAssetPath(item);
				presets.Add(AssetDatabase.LoadAssetAtPath<PGPreset>(assetPath));
			}
		}
		public bool IsConnected()
		{

#if CAM_PGDEFINE_AV3EMULATOR
			if (emulator == null) {
				return false;
			}
			if (runtime == null) {
				return false;
			}
			if (descriptor == null) {
				return false;
			}
			return true;
#else
			return false;
#endif

		}

		public void TryLoadEmu()
		{
#if CAM_PGDEFINE_AV3EMULATOR
			emulator = emulator ?? FindObjectOfType<LyumaAv3Emulator>();
			if (emulator == null) {
				throw new System.Exception("No LyumaAv3Emulator found in the scene.");
			}

			var emuRuntimes = emulator.runtimes ?? emulator.runtimes;
			runtime = emuRuntimes.FirstOrDefault(r => r.avadesc.Equals(descriptor));
			if (runtime == null) {
				throw new System.Exception("No LyumaAv3Runtime found in the scene.");
			}
#endif
		}

		public List<PGParameter> GetAllEmuParameters()
		{
			List<PGParameter> parameters = new List<PGParameter>();

#if CAM_PGDEFINE_AV3EMULATOR
			parameters.AddRange(runtime.Floats.Select(f => new PGParameter(f)));
			parameters.AddRange(runtime.Bools.Select(b => new PGParameter(b)));
			parameters.AddRange(runtime.Ints.Select(i => new PGParameter(i)));
#endif
			return parameters;
		}

		public void ApplyParametersToEmu(List<PGParameter> newParams)
		{
#if CAM_PGDEFINE_AV3EMULATOR
			foreach (var param in newParams) {

				Av3EmuParameterAccess av3EmuParameterAccess = new Av3EmuParameterAccess();
				av3EmuParameterAccess.runtime = runtime;
				av3EmuParameterAccess.paramName = param.name;

			switch (param.valueType)
				{
					case VRCExpressionParameters.ValueType.Bool:
						av3EmuParameterAccess.boolVal = param.value > 0;
						break;
					case VRCExpressionParameters.ValueType.Float:
						av3EmuParameterAccess.floatVal = param.value;
						break;
					case VRCExpressionParameters.ValueType.Int:
						av3EmuParameterAccess.intVal = (int)param.value;
						break;
					default:
						Debug.LogError("Unknown parameter type: " + param.valueType);
						break;
				}
				//av3EmuParameterAccess.intVal = (int)param.value;
				//av3EmuParameterAccess.floatVal = param.value;
				//av3EmuParameterAccess.boolVal = param.value > 0;
			}
#endif
		}

		public void UpdateEmuParameter(PGParameter emuParameter) {

		}

		public void CreatePreset()
		{
			PGPreset preset = ScriptableObject.CreateInstance<PGPreset>();
			preset.name = "New Preset";
			preset.enabled = true;
			preset.parameters = EditorApplication.isPlaying ? GetAllEmuParameters() : new List<PGParameter>();
			string path = EditorUtility.SaveFilePanelInProject("Save Preset", "New Preset", "asset", "Please enter a file name to save the preset to", A_PARAMETER_LIST_PATH);
			if (path.Length != 0) {
				AssetDatabase.CreateAsset(preset, path);
				AssetDatabase.SaveAssets();
				EditorUtility.FocusProjectWindow();
				Selection.activeObject = preset;
				EditorUtility.SetDirty(preset);
			}

			Selection.activeObject = this;
		}

		public void ResetEmuAvatar() {

#if CAM_PGDEFINE_AV3EMULATOR
			runtime.ResetAndHold = true;
			_ = WaitThenRun(1, () => runtime.ResetAndHold = false);
#endif
		}

		private async Task WaitThenRun(int ms, Func<bool> e)
		{
			await Task.Delay(ms);
			e?.Invoke();
		}
	}
}
#endif