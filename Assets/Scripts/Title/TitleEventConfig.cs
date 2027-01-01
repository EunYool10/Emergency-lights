using UnityEngine;

namespace Changbyeon
{
    /// <summary>모든 이벤트의 시간과 확률. 인스펙터에서 바로 고칠 수 있습니다.</summary>
    [CreateAssetMenu(menuName = "창변/시작 화면 이벤트 표")]
    public class TitleEventConfig : ScriptableObject
    {
        public EventSlot[] slots = Defaults();

        public static EventSlot[] Defaults() => new[]
        {
            Loop("녹화 표시등", TitleEventId.REC_Blink),
            Loop("경비원 호흡", TitleEventId.Guard_Idle),
            Loop("경비원 머리카락", TitleEventId.Guard_HairMovement),
            new EventSlot
            {
                name = "경비원 눈 깜빡임", channel = EventChannel.Eyes,
                firstMin = 1.5f, firstMax = 4f, minDelay = 3f, maxDelay = 7f,
                variants = new[] { V(TitleEventId.Guard_Blink, 0.12f, 0.2f) }
            },
            new EventSlot
            {
                name = "경비원 고개", channel = EventChannel.Guard,
                firstMin = 1f, firstMax = 1.8f, minDelay = 1.5f, maxDelay = 3f,
                variants = new[] { V(TitleEventId.Guard_HeadMovement, 1.5f, 2.1f) }
            },
            new EventSlot
            {
                name = "제목 글리치", channel = EventChannel.Title,
                firstMin = 6f, firstMax = 12f, minDelay = 8f, maxDelay = 18f,
                variants = new[] { V(TitleEventId.Title_Glitch, 0.15f, 0.25f) }
            },
            new EventSlot
            {
                name = "CCTV 잡음", channel = EventChannel.CctvSignal, waitsForIdle = true,
                firstMin = 10f, firstMax = 16f, minDelay = 7f, maxDelay = 16f,
                variants = new[] { V(TitleEventId.CCTV_Noise, 0.1f, 0.3f) }
            },
            new EventSlot
            {
                name = "CCTV 그림자", channel = EventChannel.Shadow, waitsForIdle = true,
                firstMin = 25f, firstMax = 45f, minDelay = 20f, maxDelay = 60f,
                chance = 0.75f, firstIsCertain = true,
                variants = new[]
                {
                    V(TitleEventId.CCTV_Shadow_Pass, 1f, 2f, 25f),
                    V(TitleEventId.CCTV_Shadow_Stand, 2f, 4f, 25f, 0.8f),
                    V(TitleEventId.CCTV_Shadow_Edge, 0.5f, 1f, 45f, 0.8f)
                }
            },
            new EventSlot
            {
                name = "경비원 이상 행동", channel = EventChannel.Guard, waitsForIdle = true,
                firstMin = 60f, firstMax = 75f, minDelay = 25f, maxDelay = 50f, chance = 0.35f,
                variants = new[]
                {
                    V(TitleEventId.Guard_Look_CCTV, 3.1f, 3.5f, 60f),
                    V(TitleEventId.Guard_Freeze, 2f, 3f, 60f)
                }
            }
        };

        static EventSlot Loop(string name, TitleEventId id) => new EventSlot
        {
            name = name, continuous = true, variants = new[] { new EventVariant { id = id } }
        };

        static EventVariant V(TitleEventId id, float min, float max, float unlockAt = 0f, float weight = 1f) =>
            new EventVariant { id = id, minDuration = min, maxDuration = max, unlockAt = unlockAt, weight = weight };
    }
}
