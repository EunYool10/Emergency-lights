using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    /// <summary>제목 글자만 잠깐 깨뜨립니다. 제목의 위치와 메뉴는 건드리지 않습니다.</summary>
    public class TitleGlitch : MonoBehaviour, ITitleEffect
    {
        [System.Flags] enum Kind { Split = 1, Tear = 2, Noise = 4, Blackout = 8 }

        static readonly int GlitchId = Shader.PropertyToID("_Glitch");
        static readonly int VisibleId = Shader.PropertyToID("_Visible");

        [SerializeField] RawImage image;
        [SerializeField] TitleAudio sound;

        Material material;
        Kind kinds;
        bool strong;
        float splitPixels;
        float[] blackouts;
        float blackoutLength;

        public bool Clean { get; private set; } = true;

        void Awake()
        {
            material = new Material(image.material);
            image.material = material;
            Restore();
        }

        void OnDestroy() => Destroy(material);

        public float Begin(TitleEventId id, float planned)
        {
            if (!GameSettings.Glitch) return 0f;
            strong = Random.value < 0.25f;
            float duration = strong ? Random.Range(0.3f, 0.5f) : planned;
            kinds = strong
                ? Kind.Split | Kind.Tear | Kind.Noise | (Random.value < 0.5f ? Kind.Blackout : 0)
                : Kind.Split | (Random.value < 0.5f ? Kind.Tear : Kind.Noise);
            if (!strong && Random.value < 0.15f) kinds = Kind.Blackout;
            splitPixels = Random.Range(2f, 4f) * (Random.value < 0.5f ? -1f : 1f);
            blackoutLength = Random.Range(0.05f, 0.08f);
            int count = strong && Random.value < 0.5f ? 2 : 1;
            blackouts = new float[count];
            for (int i = 0; i < count; i++) blackouts[i] = duration * (count == 1 ? 0.35f : 0.12f + 0.45f * i);
            Clean = false;
            sound.PlayOnce(TitleSound.VhsGlitch, strong ? 0.55f : 0.35f);
            return duration;
        }

        public void Tick(TitleEventId id, float elapsed, float duration, float dt)
        {
            float fade = Mathf.Clamp01((duration - elapsed) / (duration * 0.35f));
            float seed = Mathf.Floor(elapsed * 24f) + 1f;
            float split = (kinds & Kind.Split) != 0 ? splitPixels * fade : 0f;
            float tear = (kinds & Kind.Tear) != 0 ? (strong ? 16f : 8f) * fade : 0f;
            float noise = (kinds & Kind.Noise) != 0 ? (strong ? 0.5f : 0.3f) * fade : 0f;
            material.SetVector(GlitchId, new Vector4(split, tear, noise, seed));

            bool hidden = false;
            if ((kinds & Kind.Blackout) != 0)
                foreach (float at in blackouts) hidden |= elapsed >= at && elapsed < at + blackoutLength;
            float flicker = noise > 0f ? 1f - 0.25f * Mathf.Repeat(seed * 0.618f, 1f) * fade : 1f;
            material.SetFloat(VisibleId, hidden ? 0f : flicker);
        }

        public void End(TitleEventId id)
        {
            if (material != null) Restore();
        }

        void Restore()
        {
            material.SetVector(GlitchId, Vector4.zero);
            material.SetFloat(VisibleId, 1f);
            Clean = true;
        }
    }
}
