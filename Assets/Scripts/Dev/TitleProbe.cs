#if CHANGBYEON_DEV || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Changbyeon
{
    /// <summary>
    /// 개발용 빌드에서만 도는 점검 도구. 실행 인자:
    /// -probe shots|menu|keys|calendar|soak -out 폴더
    /// </summary>
    public class TitleProbe : MonoBehaviour
    {
        string folder;
        int serial;
        readonly StringBuilder log = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-probe"), o = Array.IndexOf(args, "-out");
            if (i < 0 || o < 0) return;
            var probe = new GameObject("Probe").AddComponent<TitleProbe>();
            DontDestroyOnLoad(probe.gameObject);
            probe.folder = args[o + 1];
            Directory.CreateDirectory(probe.folder);
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t != LogType.Log) probe.Say($"[{t}] {m}"); };
            probe.StartCoroutine(probe.Run(args[i + 1]));
        }

        IEnumerator Run(string mode)
        {
            yield return new WaitForSecondsRealtime(2.5f);
            yield return mode == "shots" ? Shots() : mode == "menu" ? Menu() : mode == "keys" ? Keys() : mode == "calendar" ? Calendar() : Soak();
            Say("DONE");
            Application.Quit();
        }

        void Say(string line)
        {
            log.AppendLine(line);
            File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString());
        }

        static TitleDirector Director => FindFirstObjectByType<TitleDirector>();
        static EventScheduler Events => Director.Events;

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        IEnumerator Force(TitleEventId id, params float[] at)
        {
            float limit = Time.unscaledTime + 8f;
            Events.Ask(id, 6f);
            while (!Events.IsRunning(id) && Time.unscaledTime < limit) yield return null;
            Say($"{id} 시작 {Events.IsRunning(id)}");
            float t0 = Time.unscaledTime;
            foreach (float t in at)
            {
                while (Time.unscaledTime - t0 < t) yield return null;
                yield return Shot($"{++serial:00}_{id}_{t:0.00}");
            }
            while (Events.IsRunning(id)) yield return null;
        }

        IEnumerator Shots()
        {
            yield return Shot("rest");
            yield return Force(TitleEventId.Guard_HeadMovement, 0.3f, 0.9f);
            yield return Force(TitleEventId.Guard_HeadMovement, 0.9f);
            yield return Force(TitleEventId.Guard_Blink, 0.06f);
            for (int i = 0; i < 4; i++) { yield return Force(TitleEventId.Title_Glitch, 0.04f + 0.001f * i, 0.1f + 0.001f * i); }
            yield return Force(TitleEventId.CCTV_Shadow_Pass, 0.35f, 0.5f, 0.7f);
            yield return Force(TitleEventId.CCTV_Shadow_Stand, 1f);
            yield return Force(TitleEventId.CCTV_Shadow_Edge, 0.15f, 0.35f);
            yield return Force(TitleEventId.Guard_Look_CCTV, 1.7f);
            yield return Force(TitleEventId.Guard_Freeze, 1f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("after");
        }

        void Press(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new KeyboardState(key));
        }

        IEnumerator Tap(Key key)
        {
            Press(key); yield return null; yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; yield return null;
        }

        // 원본 그림 좌표에서 실제 마우스가 닿는 대상을 찾습니다.
        GameObject Under(float x, float y)
        {
            float scale = Mathf.Min(Screen.width / 1672f, Screen.height / 941f);
            var point = new Vector2(Screen.width / 2f + (x - 836f) * scale, Screen.height / 2f - (y - 470.5f) * scale);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        }

        void Click(float x, float y)
        {
            var target = Under(x, y);
            Say($"클릭 ({x},{y}) → {(target ? target.name : "없음")}");
            if (!target) return;
            var e = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.ExecuteHierarchy(target, e, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(target, e, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator Menu()
        {
            var menu = FindFirstObjectByType<TitleMenu>();
            float[] rows = { 530, 595, 655, 716, 776 };
            foreach (float y in rows) Say($"y={y} → {Under(260, y)?.name}");

            for (int i = 1; i <= 5; i++) { yield return Tap(Key.DownArrow); Say($"아래 {i}번 → {menu.Current}"); }
            yield return Tap(Key.UpArrow); Say($"위 → {menu.Current}");
            yield return Shot("menu_quit_selected");

            foreach (float y in new[] { 530f, 595f })
            {
                Click(260, y); yield return new WaitForSecondsRealtime(0.2f);
                Say($"  알림창 {menu.PanelOpen}, 장면 {SceneManager.GetActiveScene().name}");
                yield return Shot($"menu_notice_{y}");
                Say($"  뒤쪽 설정 줄을 누르면 → {Under(260, 716)?.name ?? "막힘"}");
                if (y < 560f) Click(836, 519); else yield return Tap(Key.Escape);
                yield return null; Say($"  닫기 → 창 {menu.PanelOpen}");
            }

            Click(260, 655); yield return new WaitForSecondsRealtime(0.2f);
            Say($"크레딧 열림 {menu.PanelOpen}"); yield return Shot("menu_credits");
            Click(520, 766); yield return null; Say($"크레딧 닫기 → 열림 {menu.PanelOpen}");

            float before = Events.Time, idle = Events.IdleTime;
            Click(260, 716); yield return new WaitForSecondsRealtime(1f);
            Say($"설정 열림 {menu.PanelOpen}, 시계 +{Events.Time - before:0.0}, 머문 시간 +{Events.IdleTime - idle:0.0}, REC {Events.IsRunning(TitleEventId.REC_Blink)}");
            yield return Shot("menu_settings");
            yield return Tap(Key.Escape); Say($"Esc → 열림 {menu.PanelOpen}");
            Click(260, 716); yield return null;
            float[] kept = { GameSettings.MasterVolume, GameSettings.AmbientVolume, GameSettings.EffectVolume };
            var sliders = FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsSortMode.None).OrderBy(s => -s.transform.position.y).ToArray();
            for (int i = 0; i < 3; i++) sliders[i].value = 0.3f + 0.1f * i;
            Say($"음량 슬라이더 0.3, 0.4, 0.5 → {GameSettings.MasterVolume:0.0}, {GameSettings.AmbientVolume:0.0}, {GameSettings.EffectVolume:0.0}");
            for (int i = 0; i < 3; i++) sliders[i].value = kept[i];
            Click(1100, 542); Say($"화면 잡음 버튼 → {GameSettings.Noise}");
            Click(1100, 542); Say($"화면 잡음 버튼 → {GameSettings.Noise}");
            Click(520, 766); yield return null; Say($"닫기 → 열림 {menu.PanelOpen}");

            bool noise = GameSettings.Noise, glitch = GameSettings.Glitch;
            GameSettings.Noise = GameSettings.Glitch = false;
            Events.Ask(TitleEventId.Title_Glitch, 0.5f);
            yield return new WaitForSecondsRealtime(0.6f);
            Say($"효과 끔: 글리치 실행 {Events.IsRunning(TitleEventId.Title_Glitch)}, 경비원 {Events.IsRunning(TitleEventId.Guard_Idle)}");
            yield return Shot("menu_effects_off");
            GameSettings.Noise = noise; GameSettings.Glitch = glitch;

            var old = Events;
            SceneManager.LoadScene("Title"); yield return new WaitForSecondsRealtime(2f);
            Say($"장면 다시 열기: 이전 이벤트 정리 {old.Stopped}, 새 이벤트 {Events.IsRunning(TitleEventId.REC_Blink)}");

            foreach (var (w, h) in new[] { (1280, 800), (1720, 720), (1024, 768) })
            {
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.7f);
                Say($"{Screen.width}x{Screen.height}: " + string.Join(", ", rows.Select(y => Under(260, y)?.name)));
                yield return Shot($"size_{w}x{h}");
            }
            bool quitting = false;
            Application.quitting += () => { quitting = true; Say("게임 종료 동작"); };
            Click(260, 776); yield return new WaitForSecondsRealtime(3f);
            Say("종료 여부 " + quitting);
        }

        IEnumerator Keys()
        {
            var seen = new HashSet<TitleEventId>();
            Events.Started += id => seen.Add(id);
            for (int i = 0; i < 8; i++)
            {
                seen.Clear();
                yield return Tap(Key.Digit1 + i);
                yield return new WaitForSecondsRealtime(i == 3 ? 0.8f : 4.2f);
                if (i == 3) { yield return Shot("keys_default"); yield return new WaitForSecondsRealtime(3.5f); }
                Say($"{i + 1} → {string.Join(", ", seen)} (창 앞 {Application.isFocused})");
            }
            yield return Tap(Key.F1);
            yield return Shot("keys_list");
            var old = Events;
            yield return Tap(Key.F5); yield return new WaitForSecondsRealtime(1f);
            Say($"F5 → 이전 이벤트 정리 {old.Stopped}");
        }

        IEnumerator Calendar()
        {
            yield return Shot("calendar_now");
            for (int month = 1; month <= 12; month++)
            {
                FindFirstObjectByType<TitleDirector>().ShowMonth(month);
                yield return null;
                yield return Shot($"calendar_{month:00}");
            }
        }

        IEnumerator Soak()
        {
            var counts = new Dictionary<TitleEventId, int>();
            Events.Started += id => counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
            for (int part = 0; part <= 8; part++)
            {
                GC.Collect();
                yield return Resources.UnloadUnusedAssets();
                Say($"{Events.Time / 60f:0.0}분: 전체 {Profiler.GetTotalAllocatedMemoryLong() / 1048576f:0.0}MB, 관리 {Profiler.GetMonoUsedSizeLong() / 1048576f:0.00}MB, " +
                    $"물체 {Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length}");
                float until = Time.unscaledTime + 5f;
                int frames = 0;
                // 이벤트 시계만 빠르게 돌려 여러 시간 켜 둔 상태를 만듭니다.
                while (Time.unscaledTime < until)
                {
                    for (int i = 0; i < 40; i++) Events.Update(1f / 30f, true);
                    frames++;
                    yield return null;
                }
                Say($"  초당 {frames / 5f:0} 프레임");
            }
            foreach (var c in counts.OrderBy(c => c.Key)) Say($"{c.Key} {c.Value}회");
            foreach (var load in new[] { true, false })
            {
                float t = Time.unscaledTime; int f = 0;
                while (Time.unscaledTime - t < 4f) { f++; yield return null; }
                if (!load) Say($"평상시 초당 {f / 4f:0} 프레임");
            }
        }
    }
}
#endif
