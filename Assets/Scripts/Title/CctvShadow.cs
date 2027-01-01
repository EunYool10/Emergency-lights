using UnityEngine;

namespace Changbyeon
{
    /// <summary>
    /// 복도의 세 가지 그림자 이벤트. 형체는 복도 공간 안에서 실제로 움직이므로
    /// 벽과 문틀에 가려지고, 멀어지면 작아지며, CCTV 화면 밖으로는 나가지 않습니다.
    /// </summary>
    public class CctvShadow : MonoBehaviour, ITitleEffect
    {
        [SerializeField] ShadowFigure figure;
        [SerializeField] Transform floorShade;
        [SerializeField] CctvFeed feed;
        [SerializeField] TitleAudio sound;

        float from, to, depth, tilt, step, faultAt;
        bool pauses, faultDone;
        CctvFeed.Fault fault;

        /// <summary>시작 화면에 머문 시간. 90초가 지나면 행동이 조금 달라집니다.</summary>
        public float IdleTime { private get; set; }
        public bool Visible => figure.gameObject.activeSelf;
        public Vector3 Position => figure.transform.localPosition;

        public float Begin(TitleEventId id, float planned)
        {
            bool late = IdleTime >= 90f;
            float direction = Random.value < 0.5f ? 1f : -1f;
            pauses = false;
            step = 0f;
            switch (id)
            {
                case TitleEventId.CCTV_Shadow_Pass:
                    depth = Random.Range(4.9f, 6.3f);
                    from = -1.35f * direction;
                    to = 1.35f * direction;
                    pauses = late && Random.value < 0.5f;
                    sound.PlayOnce(TitleSound.ShadowDrag, 0.16f);
                    break;
                case TitleEventId.CCTV_Shadow_Stand:
                    depth = 6.85f;
                    from = to = Random.Range(-0.12f, 0.2f);
                    step = late && Random.value < 0.6f ? 0.9f : 0f;
                    tilt = Random.Range(9f, 24f) * direction;
                    break;
                case TitleEventId.CCTV_Shadow_Edge:
                    depth = Random.Range(1.75f, 2.0f);
                    from = 1.80f;
                    to = 1.47f;
                    break;
            }
            sound.PlayOnce(TitleSound.ShadowDrone, 0.3f);

            // 세 번에 한 번은 화면에 아무 이상도 없이 지나갑니다.
            faultDone = Random.value < 0.35f;
            fault = (CctvFeed.Fault)Random.Range(0, 5);
            faultAt = planned * Random.Range(0.3f, 0.7f);
            figure.gameObject.SetActive(true);
            floorShade.gameObject.SetActive(true);
            Tick(id, 0f, planned, 0f);
            return planned;
        }

        public void Tick(TitleEventId id, float elapsed, float duration, float dt)
        {
            float p = Mathf.Clamp01(elapsed / duration);
            float z = depth;
            float x;
            Quaternion facing;
            switch (id)
            {
                case TitleEventId.CCTV_Shadow_Pass:
                    float travel = pauses ? Halt(p) : p;
                    x = Mathf.Lerp(from, to, travel);
                    figure.Walk(travel * 11f, 20f);
                    facing = Quaternion.Euler(0f, to > from ? 90f : -90f, 0f);
                    break;
                case TitleEventId.CCTV_Shadow_Stand:
                    x = from;
                    if (p > 0.6f) z -= step;
                    figure.Stand(tilt, 0.5f * Mathf.Sin(elapsed * 1.7f));
                    facing = Quaternion.Euler(0f, 180f, 0f);
                    break;
                default:
                    float lean = Mathf.Sin(Mathf.Clamp01(p * 1.15f) * Mathf.PI);
                    x = Mathf.Lerp(from, to, lean);
                    figure.Stand(-18f, 0f);
                    facing = Quaternion.Euler(0f, 0f, 27f) * Quaternion.Euler(0f, 205f, 0f);
                    break;
            }
            figure.transform.localPosition = new Vector3(x, 0f, z);
            figure.transform.localRotation = facing;
            floorShade.localPosition = new Vector3(x, 0.01f, z);

            if (!faultDone && elapsed >= faultAt)
            {
                faultDone = true;
                feed.StartFault(fault, Random.Range(0.1f, 0.3f));
            }
        }

        public void End(TitleEventId id)
        {
            if (figure != null) figure.gameObject.SetActive(false);
            if (floorShade != null) floorShade.gameObject.SetActive(false);
        }

        // 가운데에서 잠깐 멈췄다가 다시 갑니다.
        static float Halt(float p)
        {
            if (p < 0.35f) return p / 0.35f * 0.5f;
            if (p < 0.65f) return 0.5f;
            return 0.5f + (p - 0.65f) / 0.35f * 0.5f;
        }
    }
}
