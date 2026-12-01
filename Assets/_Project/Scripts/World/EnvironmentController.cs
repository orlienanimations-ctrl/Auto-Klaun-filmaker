using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// Time of day, "film looks" (child objects holding URP Volumes) and weather (child objects holding particle systems).
    /// Looks/weather are just GameObjects that get toggled, so no render-pipeline API is needed.
    /// </summary>
    public sealed class EnvironmentController : MonoBehaviour
    {
        public EnvironmentSettings Settings;
        public Light Sun;
        [Range(0f, 24f)] public float Hour = 14f;
        [Tooltip("In-game hours per real minute. 0 = static (recommended for filming).")]
        public float HoursPerMinute;

        [Tooltip("Each entry = one selectable look (e.g. a GameObject with a URP Volume). Index 0 = default.")]
        public List<GameObject> Looks = new List<GameObject>();
        [Tooltip("Each entry = one weather effect (e.g. rain particles). They follow the camera. -1/none = clear.")]
        public List<GameObject> Weathers = new List<GameObject>();

        public int LookIndex { get; private set; }
        public int WeatherIndex { get; private set; } = -1;

        void Awake()
        {
            Services.Register(this);
            if (Sun == null) Sun = FindSun();
        }

        void OnDestroy() => Services.Unregister(this);

        void Start()
        {
            SetLook(LookIndex);
            SetWeather(WeatherIndex);
            Apply();
        }

        void Update()
        {
            if (HoursPerMinute > 0f)
            {
                Hour = Mathf.Repeat(Hour + HoursPerMinute * Time.deltaTime / 60f, 24f);
                Apply();
            }
            if (WeatherIndex >= 0 && WeatherIndex < Weathers.Count && Weathers[WeatherIndex] != null)
            {
                var cam = Camera.main;
                if (cam != null) Weathers[WeatherIndex].transform.position = cam.transform.position;
            }
        }

        public EnvironmentState State => new EnvironmentState { Hour = Hour, LookIndex = LookIndex, WeatherIndex = WeatherIndex };

        public void SetState(EnvironmentState s)
        {
            Hour = s.Hour;
            SetLook(s.LookIndex);
            SetWeather(s.WeatherIndex);
            Apply();
        }

        public void SetHour(float hour) { Hour = Mathf.Repeat(hour, 24f); Apply(); }

        public void SetLook(int index)
        {
            LookIndex = Looks.Count == 0 ? 0 : Mathf.Clamp(index, 0, Looks.Count - 1);
            for (int i = 0; i < Looks.Count; i++) if (Looks[i] != null) Looks[i].SetActive(i == LookIndex);
        }

        public void SetWeather(int index)
        {
            WeatherIndex = index < 0 || index >= Weathers.Count ? -1 : index;
            for (int i = 0; i < Weathers.Count; i++) if (Weathers[i] != null) Weathers[i].SetActive(i == WeatherIndex);
        }

        public string LookName(int i) => i >= 0 && i < Looks.Count && Looks[i] != null ? Looks[i].name : "Standard";
        public string WeatherName(int i) => i >= 0 && i < Weathers.Count && Weathers[i] != null ? Weathers[i].name : "Klar";

        public void Apply()
        {
            float t = Hour / 24f;
            if (Sun != null)
            {
                float yaw = Settings != null ? Settings.SunYaw : -30f;
                Sun.transform.rotation = Quaternion.Euler(t * 360f - 90f, yaw, 0f);
                if (Settings != null)
                {
                    Sun.color = Settings.SunColor.Evaluate(t);
                    Sun.intensity = Settings.SunIntensity.Evaluate(t);
                }
            }
            if (Settings != null)
            {
                if (Settings.ControlAmbient) RenderSettings.ambientLight = Settings.AmbientColor.Evaluate(t);
                if (Settings.ControlFog) RenderSettings.fogColor = Settings.FogColor.Evaluate(t);
            }
        }

        static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (var l in WorldRoot.FindAll<Light>())
                if (l.type == LightType.Directional) return l;
            return null;
        }
    }
}
