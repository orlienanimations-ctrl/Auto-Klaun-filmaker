using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PMW.Core
{
    /// <summary>
    /// Extensible command console (F3 in game). Modules register commands with a name, usage and help text;
    /// arguments are split by spaces ("quoted text" stays together). Example: spawn auto polizei_01
    /// </summary>
    public static class PMWCommands
    {
        public sealed class Command
        {
            public string Name;
            public string Usage;
            public string Help;
            public Func<string[], string> Run;
        }

        static readonly SortedDictionary<string, Command> s_Commands = new SortedDictionary<string, Command>(StringComparer.OrdinalIgnoreCase);
        static readonly List<string> s_Log = new List<string>();
        public static IReadOnlyList<string> Log => s_Log;
        public static IEnumerable<Command> All => s_Commands.Values;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Commands.Clear(); s_Log.Clear(); }

        public static void Register(string name, string usage, string help, Func<string[], string> run)
        {
            s_Commands[name] = new Command { Name = name, Usage = usage, Help = help, Run = run };
        }

        public static string Execute(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return "";
            var args = Split(line.Trim());
            string result;
            if (args.Count == 0) return "";
            if (string.Equals(args[0], "help", StringComparison.OrdinalIgnoreCase) || args[0] == "?") result = HelpText(args.Count > 1 ? args[1] : null);
            else if (!s_Commands.TryGetValue(args[0], out var cmd)) result = $"Unbekannter Befehl „{args[0]}“. Tippe help.";
            else
            {
                try { result = cmd.Run(args.GetRange(1, args.Count - 1).ToArray()) ?? "OK"; }
                catch (Exception e) { result = "Fehler: " + e.Message + "\nAufruf: " + cmd.Usage; }
            }
            AddLog("> " + line);
            AddLog(result);
            return result;
        }

        public static void AddLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            foreach (var l in line.Split('\n')) s_Log.Add(l);
            while (s_Log.Count > 300) s_Log.RemoveAt(0);
        }

        public static string HelpText(string name = null)
        {
            if (name != null && s_Commands.TryGetValue(name, out var c)) return $"{c.Usage}\n  {c.Help}";
            var sb = new StringBuilder("Befehle (help <befehl> für Details):\n");
            foreach (var cmd in s_Commands.Values) sb.Append("  ").Append(cmd.Usage).Append("  –  ").Append(cmd.Help).Append('\n');
            return sb.ToString().TrimEnd();
        }

        public static List<string> Split(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool quoted = false;
            foreach (char ch in line)
            {
                if (ch == '"') { quoted = !quoted; continue; }
                if (ch == ' ' && !quoted) { if (sb.Length > 0) { result.Add(sb.ToString()); sb.Clear(); } continue; }
                sb.Append(ch);
            }
            if (sb.Length > 0) result.Add(sb.ToString());
            return result;
        }

        public static float F(string[] a, int i, float fallback) =>
            i < a.Length && float.TryParse(a[i].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }
}
