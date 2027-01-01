using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    /// <summary>
    /// 경비원 그림 한 장을 가중치 그림에 따라 부드럽게 휘어 움직입니다.
    /// 고개, 눈, 머리카락, 호흡이 서로 따로 계산되고 셰이더에서 합쳐집니다.
    /// </summary>
    public class GuardAnimator : MonoBehaviour, ITitleEffect
    {
        const float RightTilt = 4f, LeftTilt = -3f, TiltHold = 0.3f;

        static readonly int PoseId = Shader.PropertyToID("_Pose");
        static readonly int HairId = Shader.PropertyToID("_Hair");
        static readonly int EyesId = Shader.PropertyToID("_Eyes");

        struct Spring
        {
            public float value, velocity;
            public void Step(float target, float frequency, float damping, float dt)
            {
                float w = frequency * 2f * Mathf.PI;
                velocity += (w * w * (target - value) - 2f * damping * w * velocity) * dt;
                value += velocity * dt;
            }
        }

        [SerializeField] RawImage image;
        [SerializeField] TitleAudio sound;

        Material material;
        float headAngle, lookAmount, stillness, breathPhase, windTime;
        float tiltTarget, tiltMove;
        int lidFrame;
        bool tiltRight = true;
        Spring sideHair, backHair, lock_, bangs;

        public float HeadAngle => headAngle;
        public bool EyesClosed => lidFrame > 0;

        void Awake()
        {
            material = new Material(image.material);
            image.material = material;
            Push();
        }

        void OnDestroy() => Destroy(material);

        public float Begin(TitleEventId id, float planned)
        {
            switch (id)
            {
                case TitleEventId.Guard_Blink:
                    return stillness > 0f ? 0f : planned;
                case TitleEventId.Guard_HeadMovement:
                    tiltTarget = (tiltRight ? RightTilt : LeftTilt) * Random.Range(0.85f, 1f);
                    tiltRight = !tiltRight;
                    tiltMove = (planned - TiltHold) * 0.5f; // 한 번 움직이는 데 0.6~0.9초
                    return planned;
                case TitleEventId.Guard_Freeze:
                    sound.Duck(true);
                    return planned;
                default:
                    return planned;
            }
        }

        public void Tick(TitleEventId id, float elapsed, float duration, float dt)
        {
            switch (id)
            {
                case TitleEventId.Guard_Idle:
                    breathPhase += dt * (1f - stillness) / 3.5f;
                    break;
                case TitleEventId.Guard_HairMovement:
                    MoveHair(dt);
                    break;
                case TitleEventId.Guard_Blink:
                    float p = elapsed / duration;
                    lidFrame = p < 0.22f || p > 0.74f ? 1 : 2;
                    break;
                case TitleEventId.Guard_HeadMovement:
                    headAngle = tiltTarget * Plateau(elapsed, tiltMove, duration);
                    break;
                case TitleEventId.Guard_Look_CCTV:
                    // 잠깐 멈춘 뒤 CCTV 쪽을 보고 1.5초 머물렀다가 돌아옵니다.
                    stillness = Plateau(elapsed, 0.3f, duration);
                    lookAmount = elapsed < 0.4f ? 0f : Plateau(elapsed - 0.4f, (duration - 1.9f) * 0.5f, duration - 0.4f);
                    headAngle = -2.2f * lookAmount;
                    break;
                case TitleEventId.Guard_Freeze:
                    stillness = Plateau(elapsed, 0.15f, duration);
                    break;
            }
        }

        public void End(TitleEventId id)
        {
            switch (id)
            {
                case TitleEventId.Guard_Blink:
                    lidFrame = 0;
                    break;
                case TitleEventId.Guard_HeadMovement:
                    headAngle = 0f;
                    break;
                case TitleEventId.Guard_Look_CCTV:
                    lookAmount = stillness = headAngle = 0f;
                    break;
                case TitleEventId.Guard_Freeze:
                    stillness = 0f;
                    sound.Duck(false);
                    break;
            }
            if (material != null) Push();
        }

        void LateUpdate() => Push();

        void MoveHair(float dt)
        {
            windTime += dt * (1f - stillness);
            float calm = 1f - 0.9f * stillness;
            float wind = (Mathf.Sin(windTime * 0.9f) + 0.5f * Mathf.Sin(windTime * 2.1f + 1.3f)) * calm;
            float head = headAngle + lookAmount * -2f;
            // 프레임이 늦어져도 튀지 않도록 잘게 나눠 계산합니다.
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.01f), 1, 12);
            float h = Mathf.Min(dt, 0.12f) / steps;
            for (int i = 0; i < steps; i++)
            {
                bangs.Step(head, 1.5f, 0.55f, h);
                lock_.Step(head, 0.95f, 0.45f, h);
                sideHair.Step(head, 0.75f, 0.42f, h);
                backHair.Step(head, 0.5f, 0.5f, h);
            }
            wave = wind;
        }

        float wave;

        void Push()
        {
            float breath = 0.5f - 0.5f * Mathf.Cos(breathPhase * 2f * Mathf.PI);
            float yaw = lookAmount * 7f;
            material.SetVector(PoseId, new Vector4(headAngle * Mathf.Deg2Rad, yaw, breath * 2.4f, 0f));
            material.SetVector(HairId, new Vector4(
                sideHair.value * 1.7f + wave * 1.3f,
                backHair.value * 1.2f + wave * 0.7f,
                lock_.value * 1.0f + wave * 0.6f,
                (bangs.value - headAngle) * 0.9f + wave * 0.35f));
            material.SetVector(EyesId, new Vector4(lidFrame, -5f * lookAmount, 1.2f * lookAmount, 0f));
        }

        // 0 → 1 → 유지 → 0, 양 끝은 천천히 시작하고 천천히 멈춥니다.
        static float Plateau(float t, float ramp, float duration) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Min(t, duration - t) / ramp);
    }
}
