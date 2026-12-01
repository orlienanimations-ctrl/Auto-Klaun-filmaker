using UnityEngine;

namespace PMW.Core
{
    public static class PMWLog
    {
        public static void Info(string msg, Object ctx = null) => Debug.Log("[PMW] " + msg, ctx);
        public static void Warn(string msg, Object ctx = null) => Debug.LogWarning("[PMW] " + msg, ctx);
        public static void Error(string msg, Object ctx = null) => Debug.LogError("[PMW] " + msg, ctx);
    }

    public static class PMWId
    {
        /// <summary>Short, file-name-safe unique id.</summary>
        public static string New(string prefix = null)
        {
            var g = System.Guid.NewGuid().ToString("N").Substring(0, 10);
            return string.IsNullOrEmpty(prefix) ? g : prefix + "_" + g;
        }

        public static string Sanitize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "unnamed";
            var chars = s.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool ok = char.IsLetterOrDigit(c) || c == '_' || c == '-';
                if (!ok) chars[i] = '_';
            }
            return new string(chars);
        }
    }
}
