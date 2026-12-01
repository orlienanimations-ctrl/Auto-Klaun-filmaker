using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    [CreateAssetMenu(menuName = "PMW/Environment Settings", fileName = "EnvironmentSettings")]
    public sealed class EnvironmentSettings : ScriptableObject
    {
        public Gradient SunColor = DefaultSunColor();
        [Tooltip("x = hour/24, y = intensity")]
        public AnimationCurve SunIntensity = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.25f, 0.2f), new Keyframe(0.35f, 1f),
            new Keyframe(0.65f, 1.1f), new Keyframe(0.78f, 0.25f), new Keyframe(0.85f, 0f), new Keyframe(1f, 0f));
        public float SunYaw = -30f;
        [Tooltip("Drive RenderSettings.ambientLight (only visible when Environment Lighting Source = Color).")]
        public bool ControlAmbient;
        public Gradient AmbientColor = DefaultSunColor();
        public bool ControlFog;
        public Gradient FogColor = DefaultSunColor();

        static Gradient DefaultSunColor()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.10f, 0.12f, 0.25f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.55f, 0.30f), 0.27f),
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.88f), 0.45f),
                    new GradientColorKey(new Color(1.00f, 0.60f, 0.35f), 0.75f),
                    new GradientColorKey(new Color(0.10f, 0.12f, 0.25f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }

    [Serializable]
    public struct EnvironmentState
    {
        public float Hour;
        public int LookIndex;
        public int WeatherIndex;
    }
}
