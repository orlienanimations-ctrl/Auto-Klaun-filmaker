using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace PMW.Core
{
    /// <summary>
    /// Interactive rebinding of one keyboard/mouse binding with conflict detection.
    /// Flow: Begin → user presses a key → Completed (with conflicts) → caller decides Swap / Keep / Undo.
    /// </summary>
    public static class PMWRebinder
    {
        public enum State { Idle, Listening, Conflict }

        public static State Current { get; private set; } = State.Idle;
        public static PMWAction Action { get; private set; }
        public static int BindingIndex { get; private set; } = -1;
        public static List<PMWInput.Conflict> Conflicts { get; private set; } = new List<PMWInput.Conflict>();
        static string s_PreviousPath;
        static InputActionRebindingExtensions.RebindingOperation s_Op;

        public static bool IsBusy => Current != State.Idle;

        public static void Begin(PMWAction action, int bindingIndex)
        {
            Cancel();
            Action = action;
            BindingIndex = bindingIndex;
            var binding = action.Action.bindings[bindingIndex];
            s_PreviousPath = binding.overridePath ?? binding.path;
            Current = State.Listening;
            PMWInput.KeyboardBlockedByUI = true;

            bool wasEnabled = action.Action.enabled;
            action.Action.Disable();
            s_Op = action.Action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Gamepad>")
                .WithControlsExcluding("<Pointer>/position")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.08f)
                .OnComplete(op => Finish(wasEnabled, cancelled: false))
                .OnCancel(op => Finish(wasEnabled, cancelled: true))
                .Start();
        }

        static void Finish(bool reEnable, bool cancelled)
        {
            s_Op?.Dispose();
            s_Op = null;
            if (reEnable) Action.Action.Enable();
            if (cancelled) { Reset(); return; }
            Conflicts = PMWInput.FindConflicts(Action, BindingIndex);
            if (Conflicts.Count > 0) { Current = State.Conflict; return; }
            Done();
        }

        /// <summary>Gives the conflicting bindings the key this binding had before.</summary>
        public static void ResolveSwap()
        {
            foreach (var c in Conflicts) PMWInput.ApplyOverride(c.Other.Action, c.OtherIndex, s_PreviousPath);
            Done();
        }

        /// <summary>Keeps the double assignment (both actions react to the key).</summary>
        public static void ResolveKeepBoth() => Done();

        /// <summary>Restores the previous key of this binding.</summary>
        public static void ResolveUndo()
        {
            PMWInput.ApplyOverride(Action.Action, BindingIndex, s_PreviousPath);
            Done();
        }

        public static void Cancel()
        {
            if (s_Op != null) { s_Op.Cancel(); s_Op?.Dispose(); s_Op = null; }
            Reset();
        }

        static void Done()
        {
            PMWInput.ApplyOverride(Action.Action, BindingIndex, Action.Action.bindings[BindingIndex].effectivePath);
            Reset();
        }

        static void Reset()
        {
            Current = State.Idle;
            Conflicts = new List<PMWInput.Conflict>();
            PMWInput.KeyboardBlockedByUI = false;
        }

        public static string ConflictText()
        {
            if (Conflicts.Count == 0 || Action == null) return "";
            var names = new List<string>();
            foreach (var c in Conflicts) names.Add($"„{c.Other.Label}“ ({c.Other.Category})");
            return $"Die Taste {PMWInput.BindingLabel(Action.Action, BindingIndex)} ist bereits belegt mit {string.Join(", ", names)}.";
        }
    }
}
