using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Changbyeon.Tests
{
    public class EventSchedulerTests
    {
        const float Step = 1f / 30f;

        sealed class Recorder : ITitleEffect
        {
            public readonly Dictionary<TitleEventId, int> open = new Dictionary<TitleEventId, int>();
            public readonly List<(TitleEventId id, float length)> begun = new List<(TitleEventId, float)>();

            public float Begin(TitleEventId id, float planned)
            {
                open[id] = open.TryGetValue(id, out int n) ? n + 1 : 1;
                Assert.AreEqual(1, open[id], id + "이(가) 겹쳐 실행되었습니다.");
                begun.Add((id, planned));
                return planned;
            }
            public void Tick(TitleEventId id, float elapsed, float duration, float dt) => Assert.AreEqual(1, open[id]);
            public void End(TitleEventId id) => Assert.AreEqual(0, --open[id]);
        }

        static (EventScheduler, Recorder) Make(int seed)
        {
            var recorder = new Recorder();
            var map = Enum.GetValues(typeof(TitleEventId)).Cast<TitleEventId>().ToDictionary(id => id, id => (ITitleEffect)recorder);
            return (new EventScheduler(TitleEventConfig.Defaults(), map, new Random(seed)), recorder);
        }

        static bool IsShadow(TitleEventId id) => id.ToString().StartsWith("CCTV_Shadow");

        [Test]
        public void EveryEventHasASlot()
        {
            var ids = TitleEventConfig.Defaults().SelectMany(s => s.variants).Select(v => v.id).ToArray();
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(TitleEventId)), ids);
        }

        [Test]
        public void FirstTimesStayInsideTheirWindows()
        {
            for (int seed = 0; seed < 150; seed++)
            {
                var (events, _) = Make(seed);
                float glitch = -1, noise = -1, shadow = -1, look = -1;
                events.Started += id =>
                {
                    if (id == TitleEventId.Title_Glitch && glitch < 0) glitch = events.Time;
                    if (id == TitleEventId.CCTV_Noise && noise < 0) noise = events.Time;
                    if (IsShadow(id) && shadow < 0) shadow = events.Time;
                    if ((id == TitleEventId.Guard_Look_CCTV || id == TitleEventId.Guard_Freeze) && look < 0) look = events.Time;
                };
                while (events.Time < 120f) events.Update(Step, true);
                Assert.That(glitch, Is.InRange(6f, 12.1f));
                Assert.That(noise, Is.InRange(10f, 16.1f));
                Assert.That(shadow, Is.InRange(5f, 10.1f));
                Assert.That(look, Is.EqualTo(-1).Or.GreaterThanOrEqualTo(60f));
            }
        }

        [Test]
        public void LongRunKeepsGapsAndRarelyRepeats()
        {
            var (events, recorder) = Make(5);
            var gaps = new List<float>();
            float ended = -1;
            events.Started += id => { if (IsShadow(id) && ended >= 0) gaps.Add(events.Time - ended); };
            events.Finished += id => { if (IsShadow(id)) ended = events.Time; };
            while (events.Time < 7200f) events.Update(Step, true);
            Assert.That(gaps.Min(), Is.GreaterThanOrEqualTo(4.9f));
            Assert.That(gaps.Max(), Is.LessThanOrEqualTo(10.1f));
            var shadows = recorder.begun.Where(b => IsShadow(b.id)).Select(b => b.id).ToArray();
            Assert.AreEqual(3, shadows.Distinct().Count());
            int repeats = shadows.Skip(1).Where((id, i) => id == shadows[i]).Count();
            Assert.Less(repeats, shadows.Length * 0.2f);
        }

        [Test]
        public void OpenPanelPausesAnomaliesWithoutResettingThem()
        {
            var (events, recorder) = Make(3);
            while (events.Time < 4f) events.Update(Step, true);
            float idle = events.IdleTime;
            while (events.Time < 200f) events.Update(Step, false);
            Assert.AreEqual(idle, events.IdleTime);
            Assert.IsFalse(recorder.begun.Any(b => IsShadow(b.id)));
            Assert.IsTrue(events.IsRunning(TitleEventId.REC_Blink));
            while (events.IdleTime < 11f) events.Update(Step, true);
            Assert.IsTrue(recorder.begun.Any(b => IsShadow(b.id)));
        }

        [Test]
        public void StopEndsEverythingAndStartsNothing()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var (events, recorder) = Make(seed);
                while (events.Time < 30f + seed) events.Update(Step, true);
                events.Stop();
                Assert.IsTrue(recorder.open.Values.All(n => n == 0));
                int count = recorder.begun.Count;
                for (int i = 0; i < 300; i++) events.Update(1f, true);
                Assert.AreEqual(count, recorder.begun.Count);
            }
        }

        [Test]
        public void RequestWaitsForTheChannelThenExpires()
        {
            var (events, recorder) = Make(1);
            while (!events.IsRunning(TitleEventId.Guard_HeadMovement)) events.Update(Step, true);
            events.Ask(TitleEventId.Guard_Look_CCTV, 5f);
            events.Update(Step, true);
            Assert.IsFalse(events.IsRunning(TitleEventId.Guard_Look_CCTV));
            for (int i = 0; i < 90; i++) events.Update(Step, true);
            Assert.IsTrue(recorder.begun.Any(b => b.id == TitleEventId.Guard_Look_CCTV));
        }

        [Test]
        public void RecLightIsLitHalfOfEachPeriod()
        {
            Assert.AreEqual(1f, RecLight.Level(0.2f));
            Assert.AreEqual(0f, RecLight.Level(0.7f));
            Assert.AreEqual(1f, RecLight.Level(0.9f * 1000 + 0.2f), 0.01f);
        }

        [Test]
        public void ProjectListensToTheNewInputSystem()
        {
            var player = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Assert.AreEqual(1, player.FindProperty("activeInputHandler").intValue);
        }

        [Test]
        public void ClockChangesOnlyTheYear()
        {
            var shown = GameClock.In2001(new DateTime(2027, 11, 23, 22, 17, 32));
            Assert.AreEqual(new DateTime(2001, 11, 23, 22, 17, 32), shown);
            Assert.AreEqual("금", GameClock.Day(shown));
            Assert.AreEqual(new DateTime(2001, 2, 28, 1, 2, 3), GameClock.In2001(new DateTime(2028, 2, 29, 1, 2, 3)));
        }
    }
}
