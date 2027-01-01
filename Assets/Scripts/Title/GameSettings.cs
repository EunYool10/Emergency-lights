using System;
using UnityEngine;

namespace Changbyeon
{
    public enum EffectQuality { Low, Medium, High }

    public static class GameSettings
    {
        public static event Action Changed;

        public static float MasterVolume { get => F("master", 0.8f); set => Set("master", value); }
        public static float AmbientVolume { get => F("ambient", 0.8f); set => Set("ambient", value); }
        public static float EffectVolume { get => F("effect", 0.8f); set => Set("effect", value); }
        public static bool Glitch { get => F("glitch", 1f) > 0.5f; set => Set("glitch", value ? 1f : 0f); }
        public static bool Noise { get => F("noise", 1f) > 0.5f; set => Set("noise", value ? 1f : 0f); }
        public static EffectQuality Quality
        {
            get => (EffectQuality)Mathf.Clamp(Mathf.RoundToInt(F("quality", 2f)), 0, 2);
            set => Set("quality", (int)value);
        }

        public static void Save() => PlayerPrefs.Save();

        static float F(string key, float fallback) => PlayerPrefs.GetFloat("settings." + key, fallback);

        static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat("settings." + key, value);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Changed = null;
    }
}
