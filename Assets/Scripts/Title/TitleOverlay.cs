using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    /// <summary>화면 전체의 옅은 VHS 잡음과 주사선. 클릭을 받지 않습니다.</summary>
    public class TitleOverlay : MonoBehaviour
    {
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int BandId = Shader.PropertyToID("_Band");

        [SerializeField] RawImage image;

        Material material;
        float nextBand, bandTime = 1f;

        void Awake()
        {
            material = new Material(image.material);
            image.material = material;
            nextBand = Random.Range(9f, 20f);
            Apply();
            GameSettings.Changed += Apply;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= Apply;
            Destroy(material);
        }

        void Apply()
        {
            image.enabled = GameSettings.Noise;
            float level = GameSettings.Quality == EffectQuality.High ? 1f : 0.6f;
            // 낮음에서는 주사선만 남깁니다.
            material.SetVector(StrengthId, new Vector4(
                GameSettings.Quality == EffectQuality.Low ? 0f : 0.022f * level, 0.045f * level, 0.02f * level, 0f));
        }

        void Update()
        {
            if (!image.enabled) return;
            float dt = Time.unscaledDeltaTime;
            bandTime += dt / 0.35f;
            if ((nextBand -= dt) <= 0f) { nextBand = Random.Range(12f, 26f); bandTime = 0f; }
            material.SetFloat(SeedId, Mathf.Floor(Mathf.Repeat(Time.unscaledTime, 600f) * 24f));
            material.SetVector(BandId, new Vector4(bandTime, bandTime < 1f && GameSettings.Quality != EffectQuality.Low ? 0.10f : 0f, 0f, 0f));
        }
    }
}
