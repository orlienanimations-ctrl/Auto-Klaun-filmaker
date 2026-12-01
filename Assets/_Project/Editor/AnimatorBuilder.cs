using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>Generates PMW_Humanoid.controller (parameters match CharacterAnimatorBridge).</summary>
    public static class AnimatorBuilder
    {
        static readonly string[][] Keywords =
        {
            new[] { "idle" },
            new[] { "walk" },
            new[] { "run", "jog", "sprint" },
            new[] { "jump_start", "jumpstart", "jump" },
            new[] { "fall", "inair", "in_air", "falling" },
            new[] { "sit", "drive", "driving", "seated" },
            new[] { "wave", "greet", "hello" },
            new[] { "dance" },
            new[] { "cheer", "clap", "celebrate", "victory" },
            new[] { "point", "angry", "shrug", "laugh" },
            new[] { "sleep", "lying", "lie_", "laying", "lay_" },
            new[] { "eat", "eating" },
            new[] { "drink", "drinking" },
            new[] { "talk", "talking", "conversation", "chat" },
            new[] { "interact", "use", "button", "pickup", "pick_up", "cook" },
            new[] { "relax", "lean", "sit_idle", "sitting_idle", "chill" },
            new[] { "wash", "shower", "clean" },
        };

        static readonly string[] Avoid = { "crouch", "strafe", "back", "left", "right", "injured", "turn", "start", "stop", "gun", "rifle", "pistol", "swim", "ladder", "crawl" };

        /// <summary>Searches the whole project for suitable humanoid clips by name.</summary>
        public static int AutoAssign(LocomotionClipSet set)
        {
            var clips = new List<AnimationClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Packages/")) continue;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip c && !c.name.StartsWith("__preview__") && !clips.Contains(c)) clips.Add(c);
            }

            int found = 0;
            AnimationClip Pick(int slot, AnimationClip current, bool allowStart = false)
            {
                if (current != null) return current;
                AnimationClip best = null;
                int bestScore = int.MinValue;
                foreach (var c in clips)
                {
                    string n = c.name.ToLowerInvariant();
                    int score = int.MinValue;
                    foreach (var k in Keywords[slot]) if (n.Contains(k)) { score = 100 - n.Length; break; }
                    if (score == int.MinValue) continue;
                    foreach (var a in Avoid) if (n.Contains(a) && !(allowStart && a == "start")) score -= 40;
                    if (c.isHumanMotion) score += 30;
                    if (n.Contains("forward") || n.Contains("_f_") || n.EndsWith("_f")) score += 10;
                    if (score > bestScore) { bestScore = score; best = c; }
                }
                if (best != null) found++;
                return best;
            }

            set.Idle = Pick(0, set.Idle);
            set.Walk = Pick(1, set.Walk);
            set.Run = Pick(2, set.Run);
            set.Jump = Pick(3, set.Jump, true);
            set.Fall = Pick(4, set.Fall);
            set.Sit = Pick(5, set.Sit);
            set.Emote1 = Pick(6, set.Emote1);
            set.Emote2 = Pick(7, set.Emote2);
            set.Emote3 = Pick(8, set.Emote3);
            set.Emote4 = Pick(9, set.Emote4);
            set.Lie = Pick(10, set.Lie);
            set.Eat = Pick(11, set.Eat);
            set.Drink = Pick(12, set.Drink);
            set.Talk = Pick(13, set.Talk);
            set.Use = Pick(14, set.Use);
            set.Relax = Pick(15, set.Relax);
            set.Wash = Pick(16, set.Wash);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return found;
        }

        public static AnimatorController Build(LocomotionClipSet set)
        {
            PMWEditorUtil.EnsureFolder(PMWPaths.Animations);
            AssetDatabase.DeleteAsset(PMWPaths.Controller);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(PMWPaths.Controller);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Emote", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("EmoteTrigger", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Activity", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("InActivity", AnimatorControllerParameterType.Bool);
            // Grounded must start true or characters begin in the fall state.
            var ps = ctrl.parameters;
            foreach (var p in ps) if (p.name == "Grounded") p.defaultBool = true;
            ctrl.parameters = ps;

            var sm = ctrl.layers[0].stateMachine;

            // Locomotion blend tree
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            if (set.Idle != null) tree.AddChild(set.Idle, 0f);
            if (set.Walk != null) tree.AddChild(set.Walk, set.WalkSpeed);
            if (set.Run != null) tree.AddChild(set.Run, set.RunSpeed);
            if (tree.children.Length == 0) Debug.LogWarning("[PMW] Keine Locomotion-Clips gesetzt – Figuren bleiben in T-Pose.");
            sm.defaultState = loco;

            // Air
            var fall = sm.AddState("Fall");
            fall.motion = set.Fall != null ? set.Fall : set.Idle;
            var jump = sm.AddState("Jump");
            jump.motion = set.Jump != null ? set.Jump : fall.motion;

            var toJump = loco.AddTransition(jump);
            toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            Quick(toJump, 0.1f);
            var jumpToFall = jump.AddTransition(fall);
            jumpToFall.hasExitTime = true; jumpToFall.exitTime = 0.8f; jumpToFall.duration = 0.15f;
            var jumpLand = jump.AddTransition(loco);
            jumpLand.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            jumpLand.AddCondition(AnimatorConditionMode.Less, 0f, "VerticalSpeed");
            Quick(jumpLand, 0.15f);
            var toFall = loco.AddTransition(fall);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            toFall.AddCondition(AnimatorConditionMode.Less, -3f, "VerticalSpeed");
            Quick(toFall, 0.2f);
            var land = fall.AddTransition(loco);
            land.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Quick(land, 0.15f);

            // Seated (vehicles)
            var sit = sm.AddState("Sit");
            sit.motion = set.Sit != null ? set.Sit : set.Idle;
            var toSit = sm.AddAnyStateTransition(sit);
            toSit.AddCondition(AnimatorConditionMode.If, 0, "Seated");
            toSit.canTransitionToSelf = false;
            Quick(toSit, 0.1f);
            var fromSit = sit.AddTransition(loco);
            fromSit.AddCondition(AnimatorConditionMode.IfNot, 0, "Seated");
            Quick(fromSit, 0.2f);

            // Emotes
            var emotes = new[] { set.Emote1, set.Emote2, set.Emote3, set.Emote4 };
            for (int i = 0; i < emotes.Length; i++)
            {
                if (emotes[i] == null) continue;
                var st = sm.AddState("Emote" + (i + 1));
                st.motion = emotes[i];
                var t = loco.AddTransition(st);
                t.AddCondition(AnimatorConditionMode.If, 0, "EmoteTrigger");
                t.AddCondition(AnimatorConditionMode.Equals, i + 1, "Emote");
                Quick(t, 0.15f);
                var back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.2f;
                var interrupt = st.AddTransition(loco);
                interrupt.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
                Quick(interrupt, 0.2f);
            }

            // Activities (life system / interactions): Act_<Name>, entered from any state, left when InActivity = false.
            var acts = new (PMW.Actors.ActivityAnim anim, AnimationClip clip)[]
            {
                (PMW.Actors.ActivityAnim.Sit, set.Sit), (PMW.Actors.ActivityAnim.Lie, set.Lie), (PMW.Actors.ActivityAnim.Eat, set.Eat),
                (PMW.Actors.ActivityAnim.Drink, set.Drink), (PMW.Actors.ActivityAnim.Talk, set.Talk), (PMW.Actors.ActivityAnim.Use, set.Use),
                (PMW.Actors.ActivityAnim.Relax, set.Relax != null ? set.Relax : set.Sit), (PMW.Actors.ActivityAnim.Wash, set.Wash != null ? set.Wash : set.Use),
            };
            foreach (var (anim, clip) in acts)
            {
                var st = sm.AddState("Act_" + anim);
                st.motion = clip != null ? clip : set.Idle;
                var enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0, "InActivity");
                enter.AddCondition(AnimatorConditionMode.Equals, (int)anim, "Activity");
                enter.canTransitionToSelf = false;
                Quick(enter, 0.25f);
                var leave = st.AddTransition(loco);
                leave.AddCondition(AnimatorConditionMode.IfNot, 0, "InActivity");
                Quick(leave, 0.3f);
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            var settings = PMWEditorUtil.Settings();
            settings.CharacterController = ctrl;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[PMW] Animator Controller erstellt: " + PMWPaths.Controller);
            return ctrl;
        }

        static void Quick(AnimatorStateTransition t, float duration)
        {
            t.hasExitTime = false;
            t.duration = duration;
        }
    }
}
