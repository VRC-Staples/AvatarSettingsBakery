#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Cam.PresetGenerator.v2{
	public class PGPresetGenerator
	{
		public static List<VRCExpressionsMenu.Control> GenerateMenuControls(List<PGPreset> presets)
		{
			if(presets == null || presets.Count == 0) {
				Debug.LogError("No presets found.");
				return null;
			}

			List<VRCExpressionsMenu.Control> controls = new List<VRCExpressionsMenu.Control>();
			foreach (PGPreset preset in presets) {
				Texture2D icon = preset.menuIcon;
				string controlName = preset.name;
				string parameterName = $"Preset_{preset.name}";

				VRCExpressionsMenu.Control.Parameter menuParameter = new VRCExpressionsMenu.Control.Parameter() {
					name = parameterName
				};

				VRCExpressionsMenu.Control control = new VRCExpressionsMenu.Control() {
					name = controlName,
					icon = icon,
					parameter = menuParameter,
					value = 1.0f,
					type = VRCExpressionsMenu.Control.ControlType.Button
				};

				controls.Add(control);
			}
			return controls;
		}

		public static AnimatorStateMachine GeneratePresetStateMachine(List<PGPreset> presets, ref AnimatorController fxController)
		{
			AnimationClip clip = Resources.Load<AnimationClip>("PGBufferAnimation");

			AnimationClip bufferAnimation = new AnimationClip();
			bufferAnimation.name = "PGBufferAnimation";
			if (clip != null) {
				foreach (var binding in AnimationUtility.GetCurveBindings(clip)) {
					AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
					AnimationUtility.SetEditorCurve(bufferAnimation, binding, curve);
				}

				foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) {
					ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
					AnimationUtility.SetObjectReferenceCurve(bufferAnimation, binding, keyframes);
				}

				AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
				AnimationUtility.SetAnimationEvents(bufferAnimation, events);
			} else {
				Debug.LogError("Buffer animation not found.");
			}
			AssetDatabase.AddObjectToAsset(bufferAnimation, fxController);

			AnimatorStateMachine rootStateMachine = new AnimatorStateMachine();
			AnimatorState entryState = new AnimatorState() { name = "Entry", motion = bufferAnimation };
			rootStateMachine.AddState(entryState, Vector3.zero);

			// Cache the existing parameters in the AnimatorController
			Dictionary<string, AnimatorControllerParameter> existingCtrlrParams = new Dictionary<string, AnimatorControllerParameter>();
			foreach (AnimatorControllerParameter parameter in fxController.parameters)
			{
				existingCtrlrParams[parameter.name] = parameter;
			}

			Vector2 statePos = new Vector2(200, 0);

			// Add preset parameters to the AnimatorController
			foreach (PGPreset preset in presets)
			{
				string presetParamName = $"Preset_{preset.name}";
				if (!existingCtrlrParams.ContainsKey(presetParamName)) {
					fxController.AddParameter(presetParamName, AnimatorControllerParameterType.Bool);
				}

				List<VRCAvatarParameterDriver.Parameter> parameterDriverParams = new List<VRCAvatarParameterDriver.Parameter>();
				foreach (PGParameter pgParameter in preset.parameters)
				{
					if (!pgParameter.enabled)
					{
						continue;
					}

					if (!existingCtrlrParams.ContainsKey(pgParameter.name))
					{
						fxController.AddParameter(new AnimatorControllerParameter()
						{
							name = pgParameter.name,
							defaultBool = false,
							defaultFloat = 0,
							defaultInt = 0,
						});
					}

					parameterDriverParams.Add(new VRCAvatarParameterDriver.Parameter()
					{
						name = pgParameter.name,
						type = VRC.SDKBase.VRC_AvatarParameterDriver.ChangeType.Set,
						value = pgParameter.value,
					});
				}

				VRCAvatarParameterDriver parameterDriver = ScriptableObject.CreateInstance<VRCAvatarParameterDriver>();
				parameterDriver.parameters = parameterDriverParams;
				AssetDatabase.AddObjectToAsset(parameterDriver, fxController);

				// Create a new state for the preset
				AnimatorState presetState = new AnimatorState()
				{
					name = preset.name,
					motion = bufferAnimation,
					behaviours = new VRCAvatarParameterDriver[] { parameterDriver },
					writeDefaultValues = true,
				};

				// Add the preset state to the root state machine
				rootStateMachine.AddState(presetState, statePos += (Vector2.down*45));

				// Add a transition from the entry state to the preset state
				AnimatorStateTransition presetTransition = new AnimatorStateTransition()
				{
					destinationState = presetState,
					hasExitTime = false,
					exitTime = 0,
					duration = 0,
					canTransitionToSelf = false
				};
				presetTransition.AddCondition(AnimatorConditionMode.If, 1, presetParamName);
				entryState.AddTransition(presetTransition);

				// Add the transition to exit
				AnimatorStateTransition exitTransition = new AnimatorStateTransition()
				{
					hasExitTime = true,
					exitTime = 1,
					duration = 0,
					canTransitionToSelf = false
				};
				exitTransition.AddCondition(AnimatorConditionMode.IfNot, 1, presetParamName);
				presetState.AddExitTransition(exitTransition);
			}


			return rootStateMachine;
		}
	}
}
#endif