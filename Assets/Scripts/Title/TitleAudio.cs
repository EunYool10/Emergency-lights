using System;
using UnityEngine;

namespace Changbyeon
{
    public enum TitleSound { VhsGlitch, CctvStatic, ShadowDrone, ShadowDrag, MenuMove, MenuSelect }

    /// <summary>소리마다 재생기를 하나씩 두어 같은 소리가 겹치지 않게 합니다.</summary>
    public class TitleAudio : MonoBehaviour
    {
        [SerializeField] AudioClip roomHum;
        [SerializeField] AudioClip cctvHiss;
        [SerializeField] AudioClip[] clips; // TitleSound 순서

        AudioSource hum, hiss;
        AudioSource[] sources;
        float[] levels;
        float duck = 1f, duckTarget = 1f, fadeOut = 1f, fadeTarget = 1f;

        void Awake()
        {
            hum = Source(roomHum, true);
            hiss = Source(cctvHiss, true);
            int n = Enum.GetValues(typeof(TitleSound)).Length;
            sources = new AudioSource[n];
            levels = new float[n];
            for (int i = 0; i < n; i++) sources[i] = Source(clips[i], false);
            Apply();
            hum.Play();
            hiss.Play();
        }

        AudioSource Source(AudioClip clip, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        public void PlayOnce(TitleSound sound, float level)
        {
            int i = (int)sound;
            bool menu = sound == TitleSound.MenuMove || sound == TitleSound.MenuSelect;
            if (sources[i].isPlaying && !menu) return;
            levels[i] = level;
            Apply();
            sources[i].Play();
        }

        /// <summary>경비원이 멈춘 동안 주변 소리를 줄입니다.</summary>
        public void Duck(bool on) => duckTarget = on ? 0.2f : 1f;
        public void FadeOut() => fadeTarget = 0f;

        void Update()
        {
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 2.5f);
            fadeOut = Mathf.MoveTowards(fadeOut, fadeTarget, Time.unscaledDeltaTime * 1.5f);
            Apply();
        }

        void Apply()
        {
            float ambient = GameSettings.MasterVolume * GameSettings.AmbientVolume * duck * fadeOut;
            hum.volume = 0.35f * ambient;
            hiss.volume = 0.06f * ambient;
            float effect = GameSettings.MasterVolume * GameSettings.EffectVolume * fadeOut;
            for (int i = 0; i < sources.Length; i++) sources[i].volume = levels[i] * effect;
        }
    }
}
