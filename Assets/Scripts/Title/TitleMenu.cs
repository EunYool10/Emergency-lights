using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Changbyeon
{
    public class TitleMenu : MonoBehaviour
    {
        const int New = 0, Continue = 1, Credits = 2, Settings = 3, Quit = 4;

        [SerializeField] Button[] buttons;
        [SerializeField] Graphic[] labels;
        [SerializeField] RectTransform selection;
        [SerializeField] GameObject settingsPanel;
        [SerializeField] Button settingsClose;
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Button creditsClose;
        [SerializeField] GameObject noticePanel; // 아직 만들지 않은 메뉴를 눌렀을 때의 알림창
        [SerializeField] Button noticeClose;
        [SerializeField] Graphic fade;
        [SerializeField] TitleAudio sound;

        static readonly Color Selected = new Color(0.98f, 0.96f, 1f);
        static readonly Color Normal = new Color(0.84f, 0.81f, 0.9f);
        static readonly Color Unavailable = new Color(0.56f, 0.53f, 0.61f);

        int current;
        bool leaving;
        GameObject opened;
        Button openedClose;

        public event Action Leaving;
        public bool PanelOpen => opened != null;
        public int Current => current;

        void Start()
        {
            foreach (int i in new[] { New, Continue })
                buttons[i].onClick.AddListener(() => Open(noticePanel, noticeClose));
            buttons[Credits].onClick.AddListener(() => Open(creditsPanel, creditsClose));
            buttons[Settings].onClick.AddListener(() => Open(settingsPanel, settingsClose));
            buttons[Quit].onClick.AddListener(QuitGame);
            settingsClose.onClick.AddListener(ClosePanels);
            noticeClose.onClick.AddListener(ClosePanels);
            creditsClose.onClick.AddListener(ClosePanels);
            settingsPanel.SetActive(false);
            creditsPanel.SetActive(false);
            noticePanel.SetActive(false);
            Highlight(New, false);
            EventSystem.current.SetSelectedGameObject(buttons[New].gameObject);
            StartCoroutine(Fade(1f, 0f, 1.2f));
        }

        void Update()
        {
            if (leaving) return;
            var keyboard = Keyboard.current;
            if (PanelOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { ClosePanels(); return; }
            // 빈 곳을 눌러 선택이 풀려도 키보드로 계속 고를 수 있게 합니다.
            if (EventSystem.current.currentSelectedGameObject == null)
                EventSystem.current.SetSelectedGameObject(PanelOpen ? openedClose.gameObject : buttons[current].gameObject);
        }

        public void Highlight(int index, bool audible = true)
        {
            if (leaving) return;
            if (audible && index != current) sound.PlayOnce(TitleSound.MenuMove, 0.4f);
            current = index;
            var row = (RectTransform)buttons[index].transform;
            selection.anchoredPosition = new Vector2(selection.anchoredPosition.x, row.anchoredPosition.y);
            for (int i = 0; i < labels.Length; i++)
                labels[i].color = i == index ? Selected : i == Continue ? Unavailable : Normal;
        }

        void QuitGame()
        {
            if (!leaving) StartCoroutine(LeaveGame());
        }

        IEnumerator LeaveGame()
        {
            BeginLeaving();
            yield return Fade(0f, 1f, 0.4f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void BeginLeaving()
        {
            sound.PlayOnce(TitleSound.MenuSelect, 0.5f);
            leaving = true;
            fade.raycastTarget = true;
            Leaving?.Invoke();
        }

        void Open(GameObject panel, Button close)
        {
            if (leaving || PanelOpen) return;
            sound.PlayOnce(TitleSound.MenuSelect, 0.5f);
            opened = panel;
            openedClose = close;
            panel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        void ClosePanels()
        {
            sound.PlayOnce(TitleSound.MenuSelect, 0.35f);
            GameSettings.Save();
            opened.SetActive(false);
            opened = null;
            EventSystem.current.SetSelectedGameObject(buttons[current].gameObject);
        }

        IEnumerator Fade(float from, float to, float length)
        {
            fade.gameObject.SetActive(true);
            for (float t = 0f; t < length; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(from, to, t / length));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, to);
            fade.gameObject.SetActive(to > 0f);
        }
    }
}
