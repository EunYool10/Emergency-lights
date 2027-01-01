using System;
using System.Collections.Generic;

namespace Changbyeon
{
    public enum TitleEventId
    {
        REC_Blink,
        Guard_Idle,
        Guard_Blink,
        Guard_HeadMovement,
        Guard_HairMovement,
        Title_Glitch,
        CCTV_Noise,
        CCTV_Shadow_Pass,
        CCTV_Shadow_Stand,
        CCTV_Shadow_Edge,
        Guard_Look_CCTV,
        Guard_Freeze
    }

    /// <summary>같은 채널의 이벤트는 동시에 하나만 실행됩니다.</summary>
    public enum EventChannel { None, Title, CctvSignal, Shadow, Guard, Eyes }

    /// <summary>이벤트의 실제 연출. End는 어떤 경로로 끝나더라도 반드시 한 번 불립니다.</summary>
    public interface ITitleEffect
    {
        /// <summary>실제 실행 시간을 돌려줍니다. 0 이하면 이번에는 실행하지 않습니다.</summary>
        float Begin(TitleEventId id, float plannedDuration);
        void Tick(TitleEventId id, float elapsed, float duration, float deltaTime);
        void End(TitleEventId id);
    }

    [Serializable]
    public class EventVariant
    {
        public TitleEventId id;
        public float weight = 1f;
        public float unlockAt;
        public float minDuration = 0.1f;
        public float maxDuration = 0.3f;
    }

    [Serializable]
    public class EventSlot
    {
        public string name;
        public EventChannel channel;
        [UnityEngine.Tooltip("처음부터 끝까지 계속 도는 이벤트")]
        public bool continuous;
        [UnityEngine.Tooltip("설정이나 크레딧 창이 열려 있는 동안 대기 시간을 세지 않음")]
        public bool waitsForIdle;
        public bool repeatable = true;
        public float firstMin;
        public float firstMax;
        public float minDelay;
        public float maxDelay;
        [UnityEngine.Range(0f, 1f)] public float chance = 1f;
        [UnityEngine.Tooltip("첫 번째 차례는 확률과 관계없이 실행")]
        public bool firstIsCertain;
        public EventVariant[] variants;
    }

    /// <summary>
    /// 시작 화면의 모든 이벤트를 시작하고 끝내는 단 하나의 관리자.
    /// 엔진 기능을 쓰지 않으므로 시간을 직접 넣어 시험할 수 있습니다.
    /// </summary>
    public sealed class EventScheduler
    {
        sealed class SlotState
        {
            public EventSlot slot;
            public float next;
            public bool fired;
            public bool finished;
            public bool hasLast;
            public TitleEventId last;
            public Run run;
        }

        sealed class Run
        {
            public TitleEventId id;
            public EventChannel channel;
            public float elapsed;
            public float duration;
        }

        sealed class Request
        {
            public TitleEventId id;
            public float expires;
        }

        const float BusyRetry = 0.25f;

        readonly List<SlotState> slots = new List<SlotState>();
        readonly List<Request> requests = new List<Request>();
        readonly Dictionary<TitleEventId, ITitleEffect> effects;
        readonly Random random;

        /// <summary>화면에 들어온 뒤 지난 시간.</summary>
        public float Time { get; private set; }
        /// <summary>창을 열지 않고 시작 화면에 머문 시간.</summary>
        public float IdleTime { get; private set; }
        public bool Stopped { get; private set; }

        public event Action<TitleEventId> Started;
        public event Action<TitleEventId> Finished;

        public EventScheduler(IEnumerable<EventSlot> config, Dictionary<TitleEventId, ITitleEffect> effects, Random random)
        {
            this.effects = effects;
            this.random = random;
            foreach (var slot in config)
                slots.Add(new SlotState { slot = slot, next = slot.continuous ? 0f : Range(slot.firstMin, slot.firstMax) });
        }

        public bool IsRunning(TitleEventId id)
        {
            foreach (var s in slots)
                if (s.run != null && s.run.id == id) return true;
            return false;
        }

        /// <summary>다른 이벤트에 반응해 실행을 부탁합니다. 채널이 비면 시작하고, 제때 비지 않으면 버립니다.</summary>
        public void Ask(TitleEventId id, float patience)
        {
            foreach (var r in requests)
                if (r.id == id) return;
            requests.Add(new Request { id = id, expires = Time + patience });
        }

        public void Update(float deltaTime, bool idle)
        {
            if (Stopped) return;
            Time += deltaTime;
            if (idle) IdleTime += deltaTime;

            foreach (var s in slots) Advance(s, deltaTime);
            ServeRequests();
            foreach (var s in slots) TryStart(s);
        }

        /// <summary>실행 중인 이벤트를 모두 끝내고 더는 시작하지 않습니다.</summary>
        public void Stop()
        {
            if (Stopped) return;
            Stopped = true;
            requests.Clear();
            foreach (var s in slots)
                if (s.run != null) Finish(s);
        }

        float Clock(SlotState s) => s.slot.waitsForIdle ? IdleTime : Time;

        void Advance(SlotState s, float deltaTime)
        {
            if (s.run == null) return;
            s.run.elapsed += deltaTime;
            if (!s.slot.continuous && s.run.elapsed >= s.run.duration) { Finish(s); return; }
            effects[s.run.id].Tick(s.run.id, s.run.elapsed, s.run.duration, deltaTime);
        }

        void TryStart(SlotState s)
        {
            if (s.run != null || s.finished || Clock(s) < s.next) return;
            if (ChannelBusy(s.slot.channel)) { s.next = Clock(s) + BusyRetry; return; }

            bool certain = !s.fired && s.slot.firstIsCertain;
            s.fired = true;
            if (!certain && random.NextDouble() >= s.slot.chance) { Postpone(s); return; }

            var variant = Pick(s);
            if (variant == null || !Launch(s, variant)) Postpone(s);
        }

        void ServeRequests()
        {
            for (int i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                if (Time > request.expires) { requests.RemoveAt(i); continue; }
                foreach (var s in slots)
                {
                    var variant = Array.Find(s.slot.variants, v => v.id == request.id);
                    if (variant == null) continue;
                    if (s.run == null && !ChannelBusy(s.slot.channel))
                    {
                        Launch(s, variant);
                        requests.RemoveAt(i);
                    }
                    break;
                }
            }
        }

        bool Launch(SlotState s, EventVariant variant)
        {
            float duration = effects[variant.id].Begin(variant.id, Range(variant.minDuration, variant.maxDuration));
            if (!s.slot.continuous && duration <= 0f) return false;
            s.run = new Run { id = variant.id, channel = s.slot.channel, duration = duration };
            s.last = variant.id;
            s.hasLast = true;
            Started?.Invoke(variant.id);
            return true;
        }

        void Finish(SlotState s)
        {
            var id = s.run.id;
            s.run = null;
            effects[id].End(id);
            if (s.slot.repeatable) Postpone(s); else s.finished = true;
            Finished?.Invoke(id);
        }

        void Postpone(SlotState s) => s.next = Clock(s) + Range(s.slot.minDelay, s.slot.maxDelay);

        EventVariant Pick(SlotState s)
        {
            float total = 0f;
            int open = 0;
            foreach (var v in s.slot.variants)
                if (Clock(s) >= v.unlockAt) open++;
            foreach (var v in s.slot.variants) total += Weight(s, v, open);
            if (total <= 0f) return null;
            double roll = random.NextDouble() * total;
            EventVariant chosen = null;
            foreach (var v in s.slot.variants)
            {
                float w = Weight(s, v, open);
                if (w <= 0f) continue;
                chosen = v;
                roll -= w;
                if (roll < 0) break;
            }
            return chosen;
        }

        // 고를 것이 둘 이상이면 바로 앞에 나온 것은 거의 나오지 않습니다.
        float Weight(SlotState s, EventVariant v, int open)
        {
            if (Clock(s) < v.unlockAt) return 0f;
            return open > 1 && s.hasLast && s.last == v.id ? v.weight * 0.15f : v.weight;
        }

        bool ChannelBusy(EventChannel channel)
        {
            if (channel == EventChannel.None) return false;
            foreach (var s in slots)
                if (s.run != null && s.run.channel == channel) return true;
            return false;
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
