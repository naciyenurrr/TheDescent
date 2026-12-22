using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Creates the character animation assets: looping clips for the jointed Blender humanoid and the
    /// Animator Controller AC_Humanoid.
    ///   Base layer:     Locomotion blend tree (idle / walk / run by Speed), Crouch blend tree, Captured
    ///   Gestures layer: Talk, Alert, Reach (arms only, over whatever the legs do)
    /// </summary>
    public static class AnimatorFactory
    {
        private const string Folder = "Assets/_Project/Art/Characters/Animation";
        private const float WalkSpeed = 2.4f, RunSpeed = 5.2f, CrouchSpeed = 1.3f;
        private const float CyclesPerMetre = 0.45f; // keeps the feet in step with the ground

        private struct Pose { public float speed, crouch, captured; }

        public static AnimatorController Build(Transform model)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Animation");
            Transform hips = Find(model, "Hips");
            string P(string joint) => AnimationUtility.CalculateTransformPath(Find(model, joint), model);

            AnimationClip Body(string name, float length, Pose pose)
            {
                var curves = new Dictionary<string, Func<float, Vector3>>();
                float move = Mathf.Clamp01(pose.speed / 1.2f), run = Mathf.Clamp01((pose.speed - 2.5f) / 2.5f);
                float leg = 32f * move * (1f + 0.5f * run) * (1f - 0.4f * pose.crouch), arm = 26f * move * (1f + 0.7f * run);
                float c = pose.crouch, up = pose.captured;
                float S(float t) => Mathf.Sin(t * Mathf.PI * 2f);
                float C(float t) => Mathf.Cos(t * Mathf.PI * 2f);
                float Breath(float t) => S(t) * 1.5f * (1f - move);
                float lean = 4f * move + 8f * run + 18f * c - 10f * up;
                curves[P("Thigh_L")] = t => new Vector3(S(t) * leg - 55f * c, 0, 0);
                curves[P("Thigh_R")] = t => new Vector3(-S(t) * leg - 55f * c, 0, 0);
                curves[P("Shin_L")] = t => new Vector3(Mathf.Max(0f, -C(t)) * leg * 1.2f + 95f * c, 0, 0);
                curves[P("Shin_R")] = t => new Vector3(Mathf.Max(0f, C(t)) * leg * 1.2f + 95f * c, 0, 0);
                curves[P("UpperArm_L")] = t => new Vector3(Mathf.Lerp(-S(t) * arm, -165f, up), 0, 4f + Breath(t) + 10f * up);
                curves[P("UpperArm_R")] = t => new Vector3(Mathf.Lerp(S(t) * arm, -165f, up), 0, -4f - Breath(t) - 10f * up);
                curves[P("Forearm_L")] = t => new Vector3(Mathf.Lerp(-15f - 25f * run, -10f, up), 0, 0);
                curves[P("Forearm_R")] = t => new Vector3(Mathf.Lerp(-15f - 25f * run, -10f, up), 0, 0);
                curves[P("Spine")] = t => new Vector3(lean + Breath(t), S(t) * 4f * move, 0);
                curves[P("Head")] = t => new Vector3(-lean * 0.5f, 0, 0);
                Vector3 rest = hips.localPosition;
                return Save(name, length, curves, P("Hips"),
                    t => rest + Vector3.up * (Mathf.Abs(S(t)) * 0.035f * move - 0.02f * run - 0.3f * c), true);
            }

            AnimationClip Arms(string name, float length, bool loop, Func<float, Vector3> upperL, Func<float, Vector3> upperR, Func<float, Vector3> foreL, Func<float, Vector3> foreR)
            {
                var curves = new Dictionary<string, Func<float, Vector3>>();
                if (upperL != null) { curves[P("UpperArm_L")] = upperL; curves[P("Forearm_L")] = foreL; }
                curves[P("UpperArm_R")] = upperR; curves[P("Forearm_R")] = foreR;
                return Save(name, length, curves, null, null, loop);
            }

            AnimationClip idle = Body("CH_Idle", 2.86f, new Pose());
            AnimationClip walk = Body("CH_Walk", 1f / (CyclesPerMetre * WalkSpeed), new Pose { speed = WalkSpeed });
            AnimationClip runClip = Body("CH_Run", 1f / (CyclesPerMetre * RunSpeed), new Pose { speed = RunSpeed });
            AnimationClip crouchIdle = Body("CH_CrouchIdle", 2.86f, new Pose { crouch = 1f });
            AnimationClip crouchWalk = Body("CH_CrouchWalk", 1f / (CyclesPerMetre * CrouchSpeed), new Pose { speed = CrouchSpeed, crouch = 1f });
            AnimationClip captured = Body("CH_Captured", 2.86f, new Pose { crouch = 0.8f, captured = 1f });
            AnimationClip talk = Arms("CH_Talk", 2.7f, true, null,
                t => new Vector3(Mathf.Sin(t * Mathf.PI * 2f) * 12f, 0, -4f), null,
                t => new Vector3(-15f - Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 24f, 0, 0));
            AnimationClip alert = Arms("CH_Alert", 1f, true,
                t => new Vector3(-25f, 0, 4f), t => new Vector3(-25f, 0, -4f), t => new Vector3(-55f, 0, 0), t => new Vector3(-55f, 0, 0));
            AnimationClip reach = Arms("CH_Reach", 0.6f, false, null,
                t => new Vector3(-75f * Mathf.Sin(t * Mathf.PI), 0, -4f), null,
                t => new Vector3(-15f + 10f * Mathf.Sin(t * Mathf.PI), 0, 0));

            // ---------------- controller ----------------
            string path = Folder + "/AC_Humanoid.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Captured", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Alert", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Reach", AnimatorControllerParameterType.Trigger);

            AnimatorState locomotion = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f); tree.AddChild(walk, WalkSpeed); tree.AddChild(runClip, RunSpeed);
            AnimatorState crouching = ac.CreateBlendTreeInController("Crouching", out BlendTree crouchTree, 0);
            crouchTree.blendParameter = "Speed"; crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(crouchIdle, 0f); crouchTree.AddChild(crouchWalk, CrouchSpeed);
            AnimatorStateMachine body = ac.layers[0].stateMachine;
            body.defaultState = locomotion;
            AnimatorState caught = body.AddState("Captured");
            caught.motion = captured;
            Link(locomotion, crouching, "Crouch", true, 0.18f);
            Link(crouching, locomotion, "Crouch", false, 0.18f);
            Link(locomotion, caught, "Captured", true, 0.33f);
            Link(crouching, caught, "Captured", true, 0.33f);
            Link(caught, locomotion, "Captured", false, 0.1f);

            ac.AddLayer("Gestures");
            AnimatorControllerLayer[] layers = ac.layers;
            layers[1].defaultWeight = 1f;
            ac.layers = layers;
            AnimatorStateMachine gestures = ac.layers[1].stateMachine;
            AnimatorState none = gestures.AddState("None");
            gestures.defaultState = none;
            AnimatorState talking = gestures.AddState("Talk"); talking.motion = talk;
            AnimatorState alerted = gestures.AddState("Alert"); alerted.motion = alert;
            AnimatorState reaching = gestures.AddState("Reach"); reaching.motion = reach;
            Link(none, talking, "Talking", true, 0.25f); Link(talking, none, "Talking", false, 0.25f);
            Link(none, alerted, "Alert", true, 0.2f); Link(alerted, none, "Alert", false, 0.3f);
            AnimatorStateTransition go = none.AddTransition(reaching);
            go.AddCondition(AnimatorConditionMode.If, 0f, "Reach"); go.hasExitTime = false; go.duration = 0.08f;
            AnimatorStateTransition back = reaching.AddTransition(none);
            back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.1f;
            // Hands go up when caught: no arm gesture may cover that pose.
            foreach (AnimatorState s in new[] { talking, alerted, reaching }) Link(s, none, "Captured", true, 0.1f);

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            return ac;
        }

        private static void Link(AnimatorState from, AnimatorState to, string parameter, bool value, float seconds)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            t.hasExitTime = false; t.hasFixedDuration = true; t.duration = seconds;
        }

        private static AnimationClip Save(string name, float length, Dictionary<string, Func<float, Vector3>> rotations,
            string positionPath, Func<float, Vector3> position, bool loop)
        {
            const int Samples = 24;
            var clip = new AnimationClip { name = name, frameRate = 60f };
            void Curves(string path, string property, Func<float, Vector3> f)
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    var curve = new AnimationCurve();
                    for (int k = 0; k <= Samples; k++) curve.AddKey(new Keyframe(length * k / Samples, f((float)k / Samples)[axis]));
                    for (int k = 0; k <= Samples; k++) AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                    for (int k = 0; k <= Samples; k++) AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property + "." + "xyz"[axis]), curve);
                }
            }
            foreach (var r in rotations) Curves(r.Key, "localEulerAnglesRaw", r.Value);
            if (position != null) Curves(positionPath, "m_LocalPosition", position);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string file = $"{Folder}/{name}.anim";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(clip, file);
            return clip;
        }

        private static Transform Find(Transform root, string joint)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == joint) return t;
            throw new InvalidOperationException("Joint not found: " + joint);
        }
    }
}
