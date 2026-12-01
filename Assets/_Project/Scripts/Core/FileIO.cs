using System;
using System.IO;
using UnityEngine;

namespace PMW.Core
{
    public static class FileIO
    {
        public static string ProductionsRoot
        {
            get
            {
                var p = Path.Combine(Application.persistentDataPath, "Productions");
                Directory.CreateDirectory(p);
                return p;
            }
        }

        public static string ExportsRoot
        {
            get
            {
                var p = Path.Combine(Application.persistentDataPath, "Exports");
                Directory.CreateDirectory(p);
                return p;
            }
        }

        /// <summary>Writes via temp file + move so a crash never leaves a half-written save.</summary>
        public static void WriteAllTextAtomic(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, content);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static void WriteAllBytesAtomic(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static void WriteStreamAtomic(string path, Action<Stream> writer)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                writer(fs);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
    }
}
