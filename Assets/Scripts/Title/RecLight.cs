using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    public class RecLight : MonoBehaviour, ITitleEffect
    {
        const float OnTime = 0.45f, Period = 0.9f, Edge = 0.03f;
        static readonly Color Lit = new Color32(0xFF, 0x20, 0x20, 0xFF);
        static readonly Color Unlit = new Color32(0x4A, 0x08, 0x0C, 0x50);

        [SerializeField] Graphic dot;
        [SerializeField] Graphic glow;
        [SerializeField] Renderer[] cctvDots;

        MaterialPropertyBlock block;

        public float Begin(TitleEventId id, float planned) { Apply(1f); return 1f; }
        public void Tick(TitleEventId id, float elapsed, float duration, float dt) => Apply(Level(elapsed));
        public void End(TitleEventId id) => Apply(1f);

        public static float Level(float elapsed)
        {
            float t = Mathf.Repeat(elapsed, Period);
            return t < OnTime ? Mathf.Clamp01(t / Edge) : 1f - Mathf.Clamp01((t - OnTime) / Edge);
        }

        void Apply(float level)
        {
            if (dot == null) return; // 장면이 닫히는 중
            dot.color = Color.Lerp(Unlit, Lit, level);
            glow.color = new Color(1f, 0.12f, 0.12f, 0.38f * level);
            block ??= new MaterialPropertyBlock();
            block.SetColor("_Color", Color.Lerp(new Color(0.2f, 0.05f, 0.08f, 0.25f), new Color(1f, 0.25f, 0.3f, 1f), level));
            foreach (var r in cctvDots)
                if (r != null) r.SetPropertyBlock(block);
        }
    }
}
