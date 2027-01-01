using UnityEngine;
using UnityEngine.UI;

namespace Changbyeon
{
    public class SettingsPanel : MonoBehaviour
    {
        static readonly string[] QualityNames = { "낮음", "보통", "높음" };

        [SerializeField] Slider master;
        [SerializeField] Slider ambient;
        [SerializeField] Slider effect;
        [SerializeField] Button glitch;
        [SerializeField] Button noise;
        [SerializeField] Button quality;
        [SerializeField] Button display;

        void Awake()
        {
            master.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; Refresh(); });
            ambient.onValueChanged.AddListener(v => { GameSettings.AmbientVolume = v; Refresh(); });
            effect.onValueChanged.AddListener(v => { GameSettings.EffectVolume = v; Refresh(); });
            glitch.onClick.AddListener(() => { GameSettings.Glitch = !GameSettings.Glitch; Refresh(); });
            noise.onClick.AddListener(() => { GameSettings.Noise = !GameSettings.Noise; Refresh(); });
            quality.onClick.AddListener(() =>
            {
                GameSettings.Quality = (EffectQuality)(((int)GameSettings.Quality + 1) % 3);
                Refresh();
            });
            display.onClick.AddListener(() =>
            {
                bool full = !Screen.fullScreen;
                var size = Screen.currentResolution;
                if (full) Screen.SetResolution(size.width, size.height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                Write(display, full ? "전체 화면" : "창 화면");
            });
        }

        void OnEnable()
        {
            Refresh();
            Write(display, Screen.fullScreen ? "전체 화면" : "창 화면");
        }

        void Refresh()
        {
            Show(master, GameSettings.MasterVolume);
            Show(ambient, GameSettings.AmbientVolume);
            Show(effect, GameSettings.EffectVolume);
            Write(glitch, GameSettings.Glitch ? "켬" : "끔");
            Write(noise, GameSettings.Noise ? "켬" : "끔");
            Write(quality, QualityNames[(int)GameSettings.Quality]);
        }

        static void Show(Slider slider, float value)
        {
            slider.SetValueWithoutNotify(value);
            slider.transform.Find("Value").GetComponent<Text>().text = Mathf.RoundToInt(value * 100f).ToString();
        }

        static void Write(Button button, string text) => button.GetComponentInChildren<Text>().text = text;
    }
}
