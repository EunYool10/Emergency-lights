using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    /// <summary>시작 화면의 시계를 돌리고 이벤트 관리자에게 시간을 넣어 줍니다.</summary>
    public class TitleDirector : MonoBehaviour
    {
        [SerializeField] TitleEventConfig config;
        [SerializeField] RecLight rec;
        [SerializeField] GuardAnimator guard;
        [SerializeField] TitleGlitch glitch;
        [SerializeField] CctvFeed feed;
        [SerializeField] CctvShadow shadow;
        [SerializeField] TitleMenu menu;
        [SerializeField] TitleAudio sound;
        [SerializeField] Text dateText;
        [SerializeField] Text dayText;
        [SerializeField] Text timeText;

        int shownSecond = -1;

        public EventScheduler Events { get; private set; }

        void Start()
        {
            Events = new EventScheduler(config.slots, new Dictionary<TitleEventId, ITitleEffect>
            {
                { TitleEventId.REC_Blink, rec },
                { TitleEventId.Guard_Idle, guard },
                { TitleEventId.Guard_Blink, guard },
                { TitleEventId.Guard_HeadMovement, guard },
                { TitleEventId.Guard_HairMovement, guard },
                { TitleEventId.Guard_Look_CCTV, guard },
                { TitleEventId.Guard_Freeze, guard },
                { TitleEventId.Title_Glitch, glitch },
                { TitleEventId.CCTV_Noise, feed },
                { TitleEventId.CCTV_Shadow_Pass, shadow },
                { TitleEventId.CCTV_Shadow_Stand, shadow },
                { TitleEventId.CCTV_Shadow_Edge, shadow }
            }, new System.Random());
            Events.Finished += React;
            menu.Leaving += Shutdown;
        }

        void Update()
        {
            // 창을 끌거나 잠깐 멈췄다 돌아와도 이벤트가 한꺼번에 몰리지 않게 합니다.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            shadow.IdleTime = Events.IdleTime;
            Events.Update(dt, !menu.PanelOpen);

            var now = GameClock.Now;
            if (now.Second == shownSecond) return;
            shownSecond = now.Second;
            dateText.text = now.ToString("yyyy. MM. dd");
            dayText.text = GameClock.Day(now);
            timeText.text = now.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        }

        // 경비원이 화면 속 그림자를 알아차리는 것은 가끔뿐입니다.
        void React(TitleEventId id)
        {
            bool isShadow = id == TitleEventId.CCTV_Shadow_Pass || id == TitleEventId.CCTV_Shadow_Stand
                || id == TitleEventId.CCTV_Shadow_Edge;
            if (Events.Stopped || !isShadow || Random.value >= 0.4f) return;
            feed.StartFault(CctvFeed.Fault.Static, 0.15f);
            Events.Ask(TitleEventId.Guard_Look_CCTV, 2.5f);
        }

        void Shutdown()
        {
            Events?.Stop();
            sound.FadeOut();
        }

        void OnDestroy()
        {
            menu.Leaving -= Shutdown;
            Events?.Stop();
        }
    }
}
