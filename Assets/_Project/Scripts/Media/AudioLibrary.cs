using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.Media
{
    public enum AudioCategory { Music, Sfx, Dialogue, Ambience }

    [Serializable]
    public sealed class AudioEntry
    {
        public string Id;
        public string DisplayName;
        public AudioCategory Category = AudioCategory.Sfx;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("Optional subtitle text shown for dialogue lines.")]
        [TextArea] public string Subtitle;

        public string Label => string.IsNullOrEmpty(DisplayName) ? (Clip != null ? Clip.name : Id) : DisplayName;
    }

    /// <summary>All sounds usable in game and film. Fill: select clips, PMW > Content > Add Selected Audio to Library.</summary>
    [CreateAssetMenu(menuName = "PMW/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        public List<AudioEntry> Entries = new List<AudioEntry>();

        public AudioEntry Find(string id)
        {
            foreach (var e in Entries) if (e != null && e.Id == id) return e;
            return null;
        }

        public IEnumerable<AudioEntry> OfCategory(AudioCategory c)
        {
            foreach (var e in Entries) if (e != null && e.Category == c) yield return e;
        }
    }
}
