#if CHANGBYEON_DEV || UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Changbyeon
{
    /// <summary>개발자용 테스트 앱에서 숫자 키로 이벤트를 바로 부릅니다. 배포용 앱에는 들어가지 않습니다.</summary>
    public class TestKeys : MonoBehaviour
    {
        static readonly (Key key, TitleEventId id, string name)[] Events =
        {
            (Key.Digit1, TitleEventId.Title_Glitch, "제목 글리치"),
            (Key.Digit2, TitleEventId.CCTV_Noise, "CCTV 잡음"),
            (Key.Digit3, TitleEventId.CCTV_Shadow_Pass, "지나가는 그림자"),
            (Key.Digit4, TitleEventId.CCTV_Shadow_Stand, "서 있는 그림자"),
            (Key.Digit5, TitleEventId.CCTV_Shadow_Edge, "구석의 그림자"),
            (Key.Digit6, TitleEventId.Guard_Look_CCTV, "CCTV를 보는 경비원"),
            (Key.Digit7, TitleEventId.Guard_Freeze, "멈춘 경비원"),
            (Key.Digit8, TitleEventId.Guard_Blink, "눈 깜빡임")
        };

        TitleDirector director;
        bool shown;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int probe = System.Array.IndexOf(args, "-probe");
            if (probe >= 0 && args[probe + 1] != "keys") return;
            DontDestroyOnLoad(new GameObject("Test Keys").AddComponent<TestKeys>().gameObject);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) shown = !shown;
            if (director == null) director = FindFirstObjectByType<TitleDirector>();
            if (director == null || director.Events == null) return;
            foreach (var e in Events)
                if (keyboard[e.key].wasPressedThisFrame) director.Events.Ask(e.id, 4f);
            if (keyboard.f5Key.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false };
            style.fontSize = Mathf.Max(13, Screen.height / 45);
            var mark = new Rect(style.fontSize, Screen.height - style.fontSize * 2.2f, style.fontSize * 12f, style.fontSize * 2f);
            GUI.color = Color.black;
            GUI.Label(new Rect(mark.x + 1f, mark.y + 1f, mark.width, mark.height), "개발자 버전", style);
            GUI.color = Color.white;
            GUI.Label(mark, "개발자 버전", style);

            if (!shown || director == null || director.Events == null) return;
            style.fontSize = Mathf.Max(11, Screen.height / 62);
            float line = style.fontSize * 1.5f, width = style.fontSize * 17f;
            var area = new Rect(Screen.width - width - 10f, Screen.height * 0.07f, width, line * (Events.Length + 3) + 12f);
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            float y = area.y + 6f;
            void Row(string text, bool on)
            {
                GUI.color = on ? new Color(1f, 0.45f, 0.5f) : Color.white;
                GUI.Label(new Rect(area.x + 10f, y, width, line + 4f), text, style);
                y += line;
            }
            for (int i = 0; i < Events.Length; i++) Row($"{i + 1}  {Events[i].name}", director.Events.IsRunning(Events[i].id));
            Row("F5  처음부터 다시", false);
            Row("F1  이 목록 숨기기", false);
            Row($"머문 시간 {director.Events.IdleTime:0}초", false);
        }
    }
}
#endif
