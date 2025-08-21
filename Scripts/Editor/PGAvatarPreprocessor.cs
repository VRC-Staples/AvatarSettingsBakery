#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Presets;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase.Editor.BuildPipeline;

namespace Cam.PresetGenerator.v2
{
	public class PGAvatarPreprocessor : IVRCSDKPreprocessAvatarCallback
	{
		// Run after VRCFury
		public int callbackOrder => 11000;

		bool IVRCSDKPreprocessAvatarCallback.OnPreprocessAvatar(GameObject avatarGameObject)
		{
			try
			{
				// Get the Preset Generator from the scene
				PGRuntime[] runtimes = GameObject.FindObjectsOfType<PGRuntime>();
				if (runtimes == null || runtimes.Length == 0)
				{
					return true;
				}

				VRCAvatarDescriptor avatarDescriptor = avatarGameObject.GetComponent<VRCAvatarDescriptor>();
				AnimatorController fxController = avatarDescriptor.baseAnimationLayers[4].animatorController as AnimatorController;
				if (fxController == null)
				{
					Debug.LogError("AnimatorController not found in the avatar descriptor.");
					return true;
				}

				PGRuntime presetGenerator = runtimes.Where(pgRuntime => pgRuntime.descriptor != null && pgRuntime.descriptor.Equals(avatarDescriptor)).FirstOrDefault();
				if (presetGenerator == null || !presetGenerator.enabled) {
					return true;
				}

				List<PGPreset> presets = presetGenerator.presets;
				if(presets == null || presets.Count == 0) {
					Debug.LogError("No presets found in the Preset Generator.");
					return true;
				}
				presets = presets.Where(p => p.enabled).ToList();

				AnimatorStateMachine presetGeneratorStateMachine = PGPresetGenerator.GeneratePresetStateMachine(presets, ref fxController);
				AnimatorControllerLayer presetLayer = new AnimatorControllerLayer
				{
					name = "Preset Gen",
					stateMachine = presetGeneratorStateMachine,
					defaultWeight = 0,
					iKPass = false,
					blendingMode = AnimatorLayerBlendingMode.Override
				};
				fxController.AddLayer(presetLayer);
				EditorUtility.SetDirty(fxController);


				VRCExpressionsMenu expressionsMenu = avatarDescriptor.expressionsMenu;
				if(expressionsMenu == null) {
					Debug.LogError("Expressions menu not found in the avatar descriptor.");
					return true;
				}

				List<VRCExpressionsMenu.Control> mainMenuControls = expressionsMenu.controls;
				if(mainMenuControls.Count >= 8) {
					Debug.LogError("Expressions menu is full. Cannot add more controls.");
					return true;
				}

				// Add to expressions menu
				List<VRCExpressionsMenu.Control> presetMenuControls = PGPresetGenerator.GenerateMenuControls(presets);

				// Create a new expressions menu for the presets
				VRCExpressionsMenu presetMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
				presetMenu.name = "Preset Generator";
				presetMenu.controls = presetMenuControls;

				string path = AssetDatabase.GetAssetPath(expressionsMenu);
				string parentFolder = System.IO.Path.GetDirectoryName(path);
				AssetDatabase.CreateAsset(presetMenu, System.IO.Path.Combine(parentFolder, "PGMenu.asset"));

				VRCExpressionsMenu.Control presetSubMenu = new VRCExpressionsMenu.Control() {
					icon = null,
					name = "Presets",
					type = VRCExpressionsMenu.Control.ControlType.SubMenu,
					subMenu = presetMenu
				};

				// Add to expressions parameters
				VRCExpressionParameters expressionParameters = avatarDescriptor.expressionParameters;
				List<VRCExpressionParameters.Parameter> parameters = expressionParameters.parameters.ToList();
				foreach (VRCExpressionsMenu.Control control in presetMenuControls) {
					string parameterName = control.parameter.name;
					if(!parameters.Any(p => p.name == parameterName)) {
						VRCExpressionParameters.Parameter newParameter = new VRCExpressionParameters.Parameter {
							name = parameterName,
							valueType = VRCExpressionParameters.ValueType.Bool,
							defaultValue = 0,
							networkSynced = false
						};
						parameters.Add(newParameter);
					}
				}
				expressionParameters.parameters = parameters.ToArray();
				EditorUtility.SetDirty(expressionParameters);

				VRCExpressionsMenu.Control appearanceMenuControl = expressionsMenu.controls
					.Where(c => c.type == VRCExpressionsMenu.Control.ControlType.SubMenu)
					.FirstOrDefault(c => c.name.Contains("Appearance"));

				VRCExpressionsMenu appearanceMenu = null;
				if(appearanceMenuControl == null) {
					appearanceMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
					appearanceMenu.name = "Appearance";
					AssetDatabase.CreateAsset(appearanceMenu, System.IO.Path.Combine(parentFolder, "PGAppearanceMenu.asset"));

					appearanceMenuControl = new VRCExpressionsMenu.Control() {
						icon = null,
						name = "Appearance",
						type = VRCExpressionsMenu.Control.ControlType.SubMenu,
						subMenu = appearanceMenu
					};
					mainMenuControls.Add(appearanceMenuControl);

				} else {
					appearanceMenu = appearanceMenuControl.subMenu;
				}

				appearanceMenu.controls.Add(presetSubMenu);
				EditorUtility.SetDirty(appearanceMenu);

				avatarDescriptor.expressionParameters = expressionParameters;
				avatarDescriptor.expressionsMenu = expressionsMenu;
				avatarDescriptor.baseAnimationLayers[4].animatorController = fxController;
				EditorUtility.SetDirty(avatarDescriptor);

				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();

			}
			catch (System.Exception e)
			{
				Debug.LogError($"Error in PGAvatarPreprocessor: {e.Message}");
			}

			return true;
		}
	}
}
#endif