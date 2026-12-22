using System;
using System.Collections.Generic;
using TheDescent.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Builds the Animator Controller AC_Humanoid from the motion capture clips in AN_Humanoid.fbx.
    ///   Base layer:     Locomotion blend tree (idle / slow walk / walk / run by Speed), LookAround, Turn, Sit,
    ///                   Crouch blend tree, Captured
    ///   Gestures layer: Talk, Alert, Reach (upper body only, over whatever the legs do)
    /// </summary>
    public static class AnimatorFactory
    {
        private const string Folder = "Assets/_Project/Art/Characters/Animation";

        public static AnimatorController Build(string clipModel)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(clipModel))
                if (o is AnimationClip c && !c.name.StartsWith("__")) clips[c.name] = c;
            AnimationClip Clip(string name) => clips.TryGetValue(name, out AnimationClip c) ? c : throw new InvalidOperationException("Clip not found: " + name);

            string path = Folder + "/AC_Humanoid.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter(new AnimatorControllerParameter { name = "Rate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ac.AddParameter("Turn", AnimatorControllerParameterType.Bool);
            ac.AddParameter("TurnLeft", AnimatorControllerParameterType.Bool);
            ac.AddParameter("LookAround", AnimatorControllerParameterType.Trigger);
            foreach (string b in new[] { "Sit", "Crouch", "Captured", "Talking", "Alert" }) ac.AddParameter(b, AnimatorControllerParameterType.Bool);
            ac.AddParameter("Reach", AnimatorControllerParameterType.Trigger);

            AnimatorState Tree(string name, params (string clip, float speed)[] children)
            {
                AnimatorState s = ac.CreateBlendTreeInController(name, out BlendTree tree, 0);
                tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
                foreach (var c in children) tree.AddChild(Clip(c.clip), c.speed);
                s.speedParameterActive = true; s.speedParameter = "Rate"; s.iKOnFeet = true;
                return s;
            }
            AnimatorStateMachine body = ac.layers[0].stateMachine;
            AnimatorState State(string name)
            {
                AnimatorState s = body.AddState(name);
                s.motion = Clip(name); s.iKOnFeet = true;
                return s;
            }

            // The thresholds are the speeds the actors really moved at, so the feet do not slide.
            AnimatorState locomotion = Tree("Locomotion", ("Idle", 0f), ("WalkSlow", CharacterAnimator.SlowWalkSpeed),
                ("Walk", CharacterAnimator.WalkSpeed), ("Run", CharacterAnimator.RunSpeed));
            AnimatorState crouching = Tree("Crouching", ("CrouchIdle", 0f), ("CrouchWalk", CharacterAnimator.CrouchSpeed));
            body.defaultState = locomotion;
            AnimatorState caught = State("Captured"), look = State("LookAround"), turn = State("Turn"), sit = State("Sit");
            turn.mirrorParameterActive = true; turn.mirrorParameter = "TurnLeft";

            Link(locomotion, crouching, "Crouch", true, 0.22f);
            Link(crouching, locomotion, "Crouch", false, 0.22f);
            Link(locomotion, sit, "Sit", true, 0.5f);
            Link(sit, locomotion, "Sit", false, 0.5f);
            Link(locomotion, turn, "Turn", true, 0.15f);
            Link(turn, locomotion, "Turn", false, 0.22f);
            Link(turn, crouching, "Crouch", true, 0.22f);
            AnimatorStateTransition glance = locomotion.AddTransition(look);
            glance.AddCondition(AnimatorConditionMode.If, 0f, "LookAround"); glance.hasExitTime = false; glance.hasFixedDuration = true; glance.duration = 0.5f;
            AnimatorStateTransition done = look.AddTransition(locomotion);
            done.hasExitTime = true; done.exitTime = 0.85f; done.hasFixedDuration = true; done.duration = 0.5f;
            AnimatorStateTransition walked = look.AddTransition(locomotion);
            walked.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed"); walked.hasExitTime = false; walked.hasFixedDuration = true; walked.duration = 0.2f;
            Link(look, crouching, "Crouch", true, 0.22f);
            Link(look, locomotion, "Talking", true, 0.3f);
            Link(look, turn, "Turn", true, 0.15f);
            foreach (AnimatorState s in new[] { locomotion, crouching, look, turn, sit }) Link(s, caught, "Captured", true, 0.33f);
            Link(caught, locomotion, "Captured", false, 0.1f);

            // ---------------- upper body ----------------
            string maskPath = Folder + "/AM_UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, maskPath); }
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);

            ac.AddLayer("Gestures");
            AnimatorControllerLayer[] layers = ac.layers;
            layers[1].defaultWeight = 1f; layers[1].avatarMask = mask;
            ac.layers = layers;
            AnimatorStateMachine gestures = ac.layers[1].stateMachine;
            AnimatorState none = gestures.AddState("None");
            gestures.defaultState = none;
            AnimatorState talking = gestures.AddState("Talk"); talking.motion = Clip("Talk");
            AnimatorState alerted = gestures.AddState("Alert"); alerted.motion = Clip("Alert");
            AnimatorState reaching = gestures.AddState("Reach"); reaching.motion = Clip("Reach");
            Link(none, talking, "Talking", true, 0.3f); Link(talking, none, "Talking", false, 0.35f);
            Link(none, alerted, "Alert", true, 0.25f); Link(alerted, none, "Alert", false, 0.35f);
            AnimatorStateTransition go = none.AddTransition(reaching);
            go.AddCondition(AnimatorConditionMode.If, 0f, "Reach"); go.hasExitTime = false; go.hasFixedDuration = true; go.duration = 0.08f;
            AnimatorStateTransition back = reaching.AddTransition(none);
            back.hasExitTime = true; back.exitTime = 0.85f; back.hasFixedDuration = true; back.duration = 0.12f;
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
    }
}
