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

    /// <summary>Runtime playback: music, one-shots and timeline cue previews.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        public AudioLibrary Library;
        AudioSource _music;
        readonly List<AudioSource> _cueSources = new List<AudioSource>();

        void Awake()
        {
            Services.Register(this);
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.spatialBlend = 0f;
        }

        void OnDestroy() => Services.Unregister(this);

        public void PlayMusic(string id, float volume = 0.6f)
        {
            var e = Library != null ? Library.Find(id) : null;
            if (e == null || e.Clip == null) { _music.Stop(); return; }
            _music.clip = e.Clip;
            _music.volume = volume * e.Volume;
            _music.Play();
        }

        public void StopMusic() => _music.Stop();

        public void PlayOneShot(string id, Vector3? position = null)
        {
            var e = Library != null ? Library.Find(id) : null;
            if (e == null || e.Clip == null) return;
            if (position.HasValue) AudioSource.PlayClipAtPoint(e.Clip, position.Value, e.Volume);
            else PlayCue(id, 0f, 1f);
        }

        /// <summary>Plays a clip from an offset (2D). Used by the sequence preview.</summary>
        public AudioSource PlayCue(string id, float offset, float volume)
        {
            var e = Library != null ? Library.Find(id) : null;
            if (e == null || e.Clip == null || offset >= e.Clip.length) return null;
            AudioSource src = null;
            foreach (var s in _cueSources) if (!s.isPlaying) { src = s; break; }
            if (src == null)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _cueSources.Add(src);
            }
            src.clip = e.Clip;
            src.volume = volume * e.Volume;
            src.time = Mathf.Clamp(offset, 0f, e.Clip.length - 0.01f);
            src.Play();
            return src;
        }

        public void StopAllCues()
        {
            foreach (var s in _cueSources) if (s != null) s.Stop();
        }
    }
}
