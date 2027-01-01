using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    /// <summary>복도 카메라. 낮은 해상도의 화면에 초당 12.5장만 찍고, 신호 오류를 입힙니다.</summary>
    public class CctvFeed : MonoBehaviour, ITitleEffect
    {
        public enum Fault { Static, Tear, Dim, Stall, ClockBreak }

        const float FrameTime = 0.08f;
        const string Garbage = "0123456789#%/-:";
        static readonly int SignalId = Shader.PropertyToID("_Signal");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        [SerializeField] Camera eye;
        [SerializeField] RawImage screen;
        [SerializeField] TextMesh dateText;
        [SerializeField] TextMesh timeText;
        [SerializeField] TitleAudio sound;
        [SerializeField] Vector4 frustum; // 왼쪽, 오른쪽, 아래, 위 (거리 1 기준)

        RenderTexture target;
        Material material;
        float untilFrame, faultTime, faultLength;
        Fault fault;
        bool faulty;
        int shownSecond = -1;

        public bool Faulty => faulty;

        void Awake()
        {
            material = new Material(screen.material);
            screen.material = material;
            eye.enabled = false;
            eye.projectionMatrix = Matrix4x4.Frustum(
                frustum.x * eye.nearClipPlane, frustum.y * eye.nearClipPlane,
                frustum.z * eye.nearClipPlane, frustum.w * eye.nearClipPlane,
                eye.nearClipPlane, eye.farClipPlane);
            CreateTarget();
            GameSettings.Changed += CreateTarget;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= CreateTarget;
            eye.targetTexture = null;
            if (target != null) { target.Release(); Destroy(target); }
            Destroy(material);
        }

        void CreateTarget()
        {
            int width = GameSettings.Quality == EffectQuality.Low ? 332 : 498;
            if (target != null && target.width == width) return;
            var old = target;
            target = new RenderTexture(width, Mathf.RoundToInt(width * 335f / 415f), 16)
            {
                name = "CCTV", antiAliasing = 4, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            eye.targetTexture = target;
            screen.texture = target;
            untilFrame = 0f;
            if (old != null) { old.Release(); Destroy(old); }
        }

        public float Begin(TitleEventId id, float planned)
        {
            StartFault((Fault)Random.Range(0, 5), planned);
            return planned;
        }

        public void Tick(TitleEventId id, float elapsed, float duration, float dt) { }
        public void End(TitleEventId id) => ClearFault();

        public void StartFault(Fault kind, float length)
        {
            if (!GameSettings.Noise || faulty) return;
            fault = kind;
            faultLength = length;
            faultTime = 0f;
            faulty = true;
            if (kind == Fault.Static || kind == Fault.Tear) sound.PlayOnce(TitleSound.CctvStatic, 0.22f);
        }

        void ClearFault()
        {
            faulty = false;
            shownSecond = -1;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (faulty && (faultTime += dt) >= faultLength) ClearFault();

            bool stalled = faulty && fault == Fault.Stall;
            untilFrame -= dt;
            bool due = untilFrame <= 0f && !stalled;
            eye.enabled = due;
            if (due) untilFrame = Mathf.Max(untilFrame + FrameTime, 0f);

            if (due) WriteClock();
            float on = faulty ? 1f : 0f;
            material.SetVector(SignalId, new Vector4(
                GameSettings.Noise ? 0.10f + (fault == Fault.Static ? 0.45f * on : 0f) : 0f,
                fault == Fault.Tear ? 0.05f * on : 0f,
                fault == Fault.Dim ? 0.45f * on : 0f,
                GameSettings.Noise ? 1f : 0f));
            material.SetFloat(SeedId, Mathf.Floor(Mathf.Repeat(Time.unscaledTime, 600f) * 15f));
        }

        void WriteClock()
        {
            bool broken = faulty && fault == Fault.ClockBreak;
            var now = GameClock.Now;
            int second = now.Second;
            if (!broken && second == shownSecond) return;
            shownSecond = broken ? -1 : second;
            dateText.text = now.ToString("yyyy-MM-dd");
            string time = now.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            timeText.text = broken ? Scramble(time) : time;
        }

        static string Scramble(string text)
        {
            var c = text.ToCharArray();
            for (int i = 0; i < c.Length; i++)
                if (Random.value < 0.5f) c[i] = Garbage[Random.Range(0, Garbage.Length)];
            return new string(c);
        }
    }
}
