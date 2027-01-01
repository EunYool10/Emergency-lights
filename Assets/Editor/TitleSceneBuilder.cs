using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Changbyeon.EditorTools
{
    /// <summary>
    /// 메뉴 [창변 > 시작 화면 다시 만들기]로 시작 화면 장면과 설정을 처음부터 만듭니다.
    /// 좌표는 원본 그림(1672×941)의 왼쪽 위를 기준으로 한 픽셀입니다.
    /// </summary>
    public static class TitleSceneBuilder
    {
        const float W = 1672f, H = 941f;
        const int CctvLayer = 8;
        const string Art = "Assets/Art/Title/", Settings = "Assets/Settings/";
        static readonly Color Ink = new Color(0.90f, 0.87f, 0.96f);

        static Font korean, mono;

        [MenuItem("창변/시작 화면 다시 만들기")]
        public static void BuildAll()
        {
            ConfigureProject();
            ImportArt();
            korean = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansKR-Medium.ttf");
            mono = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RobotoMono-Medium.ttf");
            BuildTitle();
            // 뒤에 추가한 장면은 그대로 두고 시작 화면이 맨 앞에 오게 합니다.
            const string titlePath = "Assets/Scenes/Title.unity";
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != titlePath && System.IO.File.Exists(s.path))
                .Prepend(new EditorBuildSettingsScene(titlePath, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("시작 화면을 만들었습니다.");
        }

        // ------------------------------------------------------------ 프로젝트 설정

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "은율";
            PlayerSettings.productName = "창변";
            PlayerSettings.bundleVersion = "0.1.1";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1672;
            PlayerSettings.defaultScreenHeight = 941;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.eunyool.changbyeon");

            // 메뉴는 새 입력 방식으로 움직입니다. 예전 방식(0)이면 마우스와 키보드가 메뉴에 닿지 않습니다.
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();

            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(CctvLayer).stringValue = "CCTV";
            tags.ApplyModifiedPropertiesWithoutUndo();

            string pipelinePath = Settings + "Pipeline.asset", rendererPath = Settings + "Renderer.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.msaaSampleCount = 4;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
                QualitySettings.vSyncCount = 1;
            }
        }

        static void ImportArt()
        {
            foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Title" })
                         .Select(AssetDatabase.GUIDToAssetPath))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(path);
                t.textureType = TextureImporterType.Default;
                t.npotScale = TextureImporterNPOTScale.None;
                t.mipmapEnabled = false;
                t.wrapMode = TextureWrapMode.Clamp;
                t.alphaIsTransparency = false;
                t.sRGBTexture = !(path.Contains("weights") || path.Contains("gaze"));
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.maxTextureSize = 2048;
                t.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------ 시작 화면

        static void BuildTitle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BlankCamera();
            var sound = BuildSound();
            var cctv = BuildCctvWorld(sound, out var cctvDot, out var cctvFeed, out var cctvShadow);

            var canvas = NewCanvas("Canvas");
            var stage = Child("Stage", canvas.transform);
            stage.sizeDelta = new Vector2(W, H);

            var layer1 = Layer("1_Background", stage);
            Picture("Room", layer1, "background.png", 0, 0, W, H);
            var calendar = Picture("Calendar", layer1, "calendar_2001.png", 691, 76, 218, 258);
            calendar.uvRect = new Rect(1f / 880f, 521f / 780f, 218f / 880f, 258f / 780f);

            var layer2 = Layer("2_CCTV", stage);
            var screen = Picture("Screen", layer2, null, 650, 375, 415, 335);
            screen.texture = Texture("cctv_plate.png");
            screen.material = Material("CctvScreen", "Changbyeon/CCTV Screen", m => m.SetTexture("_Mask", Texture("cctv_mask.png")));
            Set(cctvFeed, ("screen", screen));

            var layer3 = Layer("3_Character", stage);
            var guardImage = Picture("Guard", layer3, "guard.png", 960, 0, 768, 997);
            guardImage.material = Material("GuardWarp", "Changbyeon/Guard Warp", m =>
            {
                m.SetTexture("_WeightsA", Texture("guard_weights_a.png"));
                m.SetTexture("_WeightsB", Texture("guard_weights_b.png"));
                m.SetTexture("_Eyelids", Texture("guard_eyelids.png"));
                m.SetTexture("_Gaze", Texture("guard_gaze.png"));
            });
            var guard = guardImage.gameObject.AddComponent<GuardAnimator>();
            Set(guard, ("image", guardImage), ("sound", sound));

            var layer4 = Layer("4_Title", stage);
            Picture("Line", layer4, "title_line.png", 44, 374, 716, 20);
            Picture("Subtitle", layer4, "subtitle.png", 170, 396, 450, 50);
            // 글자가 어긋나도 잘리지 않게 그림보다 48픽셀씩 넓은 자리를 씁니다.
            const float Pad = 48f;
            var title = Picture("Title", layer4, "title.png", 44 - Pad, 160 - Pad, 661 + Pad * 2, 214 + Pad * 2);
            title.uvRect = new Rect(-Pad / 661f, -Pad / 214f, 1 + Pad * 2 / 661f, 1 + Pad * 2 / 214f);
            title.material = Material("TitleGlitch", "Changbyeon/Title Glitch", null);
            var glitch = title.gameObject.AddComponent<TitleGlitch>();
            Set(glitch, ("image", title), ("sound", sound));

            var layer5 = Layer("5_UI", stage);
            var date = Label("Date", layer5, "2001. 11. 23", korean, 27, 34, 20, 190, 42, TextAnchor.MiddleLeft);
            var day = Label("Day", layer5, "금", korean, 24, 223, 20, 40, 42, TextAnchor.MiddleLeft);
            var time = Label("Time", layer5, "22:17:32", korean, 27, 267, 20, 160, 42, TextAnchor.MiddleLeft);
            Label("Place", layer5, "창변아파트", korean, 25, 33, 55, 150, 42, TextAnchor.MiddleLeft);
            Label("Room", layer5, "경비실", korean, 25, 170, 55, 120, 42, TextAnchor.MiddleLeft);

            Picture("REC", layer5, "rec_text.png", 1540, 20, 72, 42);
            var glow = Picture("REC Glow", layer5, null, 1605, 20, 44, 44);
            glow.material = Material("RecGlow", "UI/Default", null);
            glow.texture = DotTexture("rec_glow", 64, true);
            var dot = Picture("REC Dot", layer5, null, 1616, 31, 22, 22);
            dot.texture = DotTexture("rec_dot", 64, false);
            var rec = dot.gameObject.AddComponent<RecLight>();
            Set(rec, ("dot", dot), ("glow", glow), ("cctvDots", new UnityEngine.Object[] { cctvDot }));

            var overlayLayer = Layer("6_Overlay", stage);
            var overlayImage = Picture("VHS", overlayLayer, null, 0, 0, W, H);
            overlayImage.material = Material("StageOverlay", "Changbyeon/Stage Overlay", null);
            Set(overlayImage.gameObject.AddComponent<TitleOverlay>(), ("image", overlayImage));

            var menu = BuildMenu(layer5, stage, sound);
            BuildLetterbox(stage);

            var config = AssetDatabase.LoadAssetAtPath<TitleEventConfig>(Settings + "TitleEvents.asset");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<TitleEventConfig>();
                AssetDatabase.CreateAsset(config, Settings + "TitleEvents.asset");
            }
            var director = new GameObject("Title Director").AddComponent<TitleDirector>();
            Set(director, ("config", config), ("rec", rec), ("guard", guard), ("glitch", glitch), ("feed", cctvFeed),
                ("shadow", cctvShadow), ("menu", menu), ("sound", sound), ("dateText", date), ("dayText", day), ("timeText", time), ("calendar", calendar));

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Title.unity");
        }

        static TitleAudio BuildSound()
        {
            AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Title/{n}.wav");
            var sound = new GameObject("Title Audio").AddComponent<TitleAudio>();
            Set(sound, ("roomHum", Clip("room_hum")), ("cctvHiss", Clip("cctv_hiss")), ("clips", new UnityEngine.Object[]
            {
                Clip("vhs_glitch"), Clip("cctv_static"), Clip("shadow_drone"), Clip("shadow_drag"), Clip("menu_move"), Clip("menu_select")
            }));
            return sound;
        }

        // ------------------------------------------------------------ CCTV 속 복도

        static GameObject BuildCctvWorld(TitleAudio sound, out Renderer dot, out CctvFeed feed, out CctvShadow shadow)
        {
            // 원본 그림 속 복도의 소실점과 바닥 선에서 구한 카메라. 세로 1은 거리 1m에서의 1m입니다.
            const float Eye = 1.1f, L = -0.3985f, R = 0.5592f, B = -0.4846f, T = 0.2885f;
            var root = new GameObject("CCTV Corridor");
            Transform Solid(string n, PrimitiveType type, Vector3 pos, Vector3 size, Material m)
            {
                var g = GameObject.CreatePrimitive(type);
                UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
                g.name = n;
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = pos;
                g.transform.localScale = size;
                var r = g.GetComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                return g.transform;
            }

            const float Far = 7.5f;
            Solid("Corridor Picture", PrimitiveType.Quad, new Vector3((L + R) / 2 * Far, Eye + (B + T) / 2 * Far, Far),
                new Vector3((R - L) * Far, (T - B) * Far, 1f),
                Material("CctvPlate", "Changbyeon/CCTV Plate", m => m.mainTexture = Texture("cctv_plate.png")));
            var wall = Material("CctvOccluder", "Changbyeon/CCTV Occluder", null);
            Solid("Left Wall", PrimitiveType.Cube, new Vector3(-0.80f, 1.5f, 3.9f), new Vector3(0.05f, 4f, 6.6f), wall);
            Solid("Right Wall", PrimitiveType.Cube, new Vector3(0.87f, 1.5f, 4.75f), new Vector3(0.05f, 4f, 4.9f), wall);
            Solid("End Wall", PrimitiveType.Cube, new Vector3(0f, 1.5f, 7.25f), new Vector3(4f, 4f, 0.05f), wall);

            var shade = Solid("Floor Shade", PrimitiveType.Quad, Vector3.zero, new Vector3(1.2f, 0.7f, 1f),
                Material("CctvFloorShade", "Changbyeon/CCTV Soft Dot", m => m.SetColor("_Color", new Color(0.01f, 0.01f, 0.02f, 0.6f))));
            shade.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shade.gameObject.SetActive(false);

            var figure = new GameObject("Shadow Figure").AddComponent<ShadowFigure>();
            figure.transform.SetParent(root.transform, false);
            Set(figure, ("material", Material("CctvShadowFigure", "Changbyeon/CCTV Shadow Figure", null)), ("layer", CctvLayer));

            var eye = new GameObject("CCTV Camera", typeof(Camera), typeof(UniversalAdditionalCameraData)).GetComponent<Camera>();
            eye.transform.SetParent(root.transform, false);
            eye.transform.localPosition = new Vector3(0f, Eye, 0f);
            eye.cullingMask = 1 << CctvLayer;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.nearClipPlane = 0.3f;
            eye.farClipPlane = 12f;
            eye.depth = -2;
            eye.allowHDR = false;
            eye.allowMSAA = true;
            eye.enabled = false;

            // 글자 위치는 3배로 확대한 화면 그림의 픽셀로 적었습니다.
            Vector3 At(float x, float y) => new Vector3((x - 578f) / 650f, Eye - (y - 480f) / 650f, 2f);
            TextMesh Osd(string n, string text, float x, float y, TextAnchor anchor, float size)
            {
                var g = new GameObject(n, typeof(MeshRenderer), typeof(TextMesh));
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = At(x, y);
                g.transform.localRotation = Quaternion.Euler(0f, 0f, 1.4f);
                g.transform.localScale = new Vector3(0.92f, 1f, 1f);
                var t = g.GetComponent<TextMesh>();
                t.font = mono;
                t.fontSize = 64;
                t.characterSize = size;
                t.anchor = anchor;
                t.text = text;
                t.color = Color.white;
                g.GetComponent<MeshRenderer>().sharedMaterial = mono.material;
                return t;
            }
            Osd("Channel", "CH.01", 150, 244, TextAnchor.MiddleLeft, 0.0168f);
            var date = Osd("Date", "2001-11-23", 1232, 205, TextAnchor.MiddleRight, 0.0168f);
            var time = Osd("Time", "22:17:32", 1230, 287, TextAnchor.MiddleRight, 0.0168f);
            Osd("REC", "REC", 205, 985, TextAnchor.MiddleLeft, 0.0125f);
            var rec = Solid("REC Dot", PrimitiveType.Quad, At(178, 985), new Vector3(0.037f, 0.037f, 1f),
                Material("CctvRecDot", "Changbyeon/CCTV Soft Dot", m => { m.SetFloat("_Edge", 0.25f); m.renderQueue = 3000; }));
            dot = rec.GetComponent<Renderer>();

            feed = eye.gameObject.AddComponent<CctvFeed>();
            Set(feed, ("eye", eye), ("dateText", date), ("timeText", time), ("sound", sound), ("frustum", new Vector4(L, R, B, T)));
            shadow = root.AddComponent<CctvShadow>();
            Set(shadow, ("figure", figure), ("floorShade", shade), ("feed", feed), ("sound", sound));
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CctvLayer;
            return root;
        }

        // ------------------------------------------------------------ 메뉴와 창

        static TitleMenu BuildMenu(RectTransform ui, RectTransform stage, TitleAudio sound)
        {
            var root = Layer("Menu", ui);
            var menu = root.gameObject.AddComponent<TitleMenu>();
            string[] names = { "new", "continue", "credits", "settings", "quit" };
            float[] rows = { 530, 595, 655, 716, 776 };

            var selection = Child("Selection", root);
            Place(selection, 114, 487, 336, 86);
            var frame = Picture("Frame", selection, "menu_frame.png", 0, 0, 336, 86);
            Stretch(frame.rectTransform);
            var arrow = Picture("Arrow", selection, "menu_arrow.png", 50, 21, 32, 44);
            arrow.color = Ink;

            var buttons = new Button[5];
            var labels = new Graphic[5];
            for (int i = 0; i < 5; i++)
            {
                var row = Child("Item " + names[i], root);
                Place(row, 124, rows[i] - (i == 0 ? 33 : 30), 316, i == 0 ? 66 : 60);
                // 선택 칸의 중심이 글자 줄과 맞도록 기준점을 글자 높이에 둡니다.
                var hit = row.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                buttons[i] = row.gameObject.AddComponent<Button>();
                buttons[i].transition = Selectable.Transition.None;
                var item = row.gameObject.AddComponent<TitleMenuItem>();
                Set(item, ("menu", menu), ("index", i));
                labels[i] = Picture("Label", row, $"label_{names[i]}.png", 86, i == 0 ? 11 : 8, 150, 44);
            }
            for (int i = 0; i < 5; i++) Link(buttons[i], buttons[(i + 4) % 5], buttons[(i + 1) % 5]);

            var settings = Panel("Settings", ui, "설정", out var settingsClose);
            BuildSettings(settings, settingsClose);

            var credits = Panel("Credits", ui, "크레딧", out var creditsClose);
            BuildCredits(credits);

            var notice = BuildNotice(ui, out var noticeClose);

            var fade = Solid("Fade", stage, Color.black, 0, 0, W, H);
            fade.raycastTarget = false;
            fade.gameObject.SetActive(false);

            Set(menu, ("buttons", buttons), ("labels", labels), ("selection", selection), ("settingsPanel", settings.gameObject),
                ("settingsClose", settingsClose), ("creditsPanel", credits.gameObject), ("creditsClose", creditsClose), ("noticePanel", notice.gameObject), ("noticeClose", noticeClose), ("fade", fade), ("sound", sound));
            settings.gameObject.SetActive(false);
            credits.gameObject.SetActive(false);
            notice.gameObject.SetActive(false);
            return menu;
        }

        // 아직 만들지 않은 메뉴를 누르면 뜨는 작은 알림창. 뒤쪽 메뉴는 창을 닫을 때까지 눌리지 않습니다.
        static RectTransform BuildNotice(RectTransform parent, out Button close)
        {
            var notice = Layer("Notice", parent);
            notice.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            const float X = 556, Y = 372, Width = 560, Height = 196;
            var line = new Color(0.83f, 0.78f, 0.92f);
            Solid("Edge", notice, line, X, Y, Width, Height);
            Solid("Body", notice, new Color(0.008f, 0.006f, 0.016f), X + 2, Y + 2, Width - 4, Height - 4);
            Label("Message", notice, "개발자들이 열심히 개발하고 있어요", korean, 26, X, Y + 40, Width, 50, TextAnchor.MiddleCenter);
            close = TextButton("Close", notice, "확인", X + Width / 2 - 70, Y + 122, 140, 50, TextAnchor.MiddleCenter);
            return notice;
        }

        static RectTransform Panel(string name, RectTransform parent, string heading, out Button close)
        {
            var panel = Layer(name, parent);
            var back = panel.gameObject.AddComponent<Image>();
            back.color = new Color(0.006f, 0.005f, 0.012f, 0.995f);
            Label("Heading", panel, heading, korean, 34, 496, 158, 400, 50, TextAnchor.MiddleLeft);
            Solid("Rule", panel, new Color(0.55f, 0.5f, 0.66f, 0.7f), 496, 222, 680, 2);
            close = TextButton("Close", panel, "닫기", 496, 742, 120, 48, TextAnchor.MiddleLeft);
            return panel;
        }

        static void BuildCredits(RectTransform panel)
        {
            float y = 252;
            foreach (var (role, names) in new[]
            {
                ("총괄", "은율"), ("부총괄", "승준"), ("서포터", "진, 우겸"), ("테스터", "윤성, 호승, 예찬"),
                ("GUI", "이수연 / 이윤우"), ("디자인", "구한나")
            })
            {
                Label(role, panel, role, korean, 24, 496, y, 260, 48, TextAnchor.MiddleLeft);
                Label(role + " Names", panel, names, korean, 24, 776, y, 400, 48, TextAnchor.MiddleRight);
                Solid(role + " Rule", panel, new Color(0.4f, 0.36f, 0.5f, 0.35f), 496, y + 56, 680, 1);
                y += 66;
            }
        }

        static void BuildSettings(RectTransform panel, Button close)
        {
            float y = 252;
            RectTransform Row(string text)
            {
                Label(text, panel, text, korean, 24, 496, y, 260, 48, TextAnchor.MiddleLeft);
                Solid(text + " Rule", panel, new Color(0.4f, 0.36f, 0.5f, 0.35f), 496, y + 56, 680, 1);
                var place = Child(text + " Control", panel);
                Place(place, 776, y, 400, 48);
                y += 66;
                return place;
            }
            var master = VolumeSlider(Row("전체 음량"));
            var ambient = VolumeSlider(Row("환경음"));
            var effect = VolumeSlider(Row("효과음"));
            Button Choice(string text, string value) => TextButton("Button", Row(text), value, 0, 0, 400, 48, TextAnchor.MiddleRight);
            var glitch = Choice("제목 글리치", "켬");
            var noise = Choice("화면 잡음", "켬");
            var quality = Choice("효과 품질", "높음");
            var display = Choice("화면", "전체 화면");
            Set(panel.gameObject.AddComponent<SettingsPanel>(), ("master", master), ("ambient", ambient), ("effect", effect),
                ("glitch", glitch), ("noise", noise), ("quality", quality), ("display", display));
            var order = new Selectable[] { master, ambient, effect, glitch, noise, quality, display, close };
            for (int i = 0; i < order.Length; i++)
                Link(order[i], order[(i + order.Length - 1) % order.Length], order[(i + 1) % order.Length]);
        }

        static Slider VolumeSlider(RectTransform row)
        {
            var slider = row.gameObject.AddComponent<Slider>();
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Solid("Track", row, new Color(0.4f, 0.36f, 0.5f, 0.6f), 0, 22, 320, 4);
            var fillArea = Child("Fill Area", row);
            Place(fillArea, 0, 22, 320, 4);
            var fill = Solid("Fill", fillArea, Ink, 0, 0, 0, 4);
            var handleArea = Child("Handle Area", row);
            Place(handleArea, 0, 10, 320, 28);
            var handle = Solid("Handle", handleArea, Color.white, 0, 0, 10, 28);
            foreach (var r in new[] { fill.rectTransform, handle.rectTransform })
            {
                r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0, 1);
                r.anchoredPosition = Vector2.zero;
            }
            fill.rectTransform.sizeDelta = Vector2.zero;
            handle.rectTransform.sizeDelta = new Vector2(10, 0);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.colors = Tint();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;
            Label("Value", row, "80", korean, 22, 330, 0, 70, 48, TextAnchor.MiddleRight);
            return slider;
        }

        static Button TextButton(string name, RectTransform parent, string text, float x, float y, float w, float h, TextAnchor anchor)
        {
            var rect = Child(name, parent);
            Place(rect, x, y, w, h);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            var label = Label("Text", rect, text, korean, 24, 0, 0, w, h, anchor);
            label.color = Color.white;
            button.targetGraphic = label;
            button.colors = Tint();
            return button;
        }

        static ColorBlock Tint()
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = new Color(0.68f, 0.65f, 0.75f);
            c.highlightedColor = c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.7f, 1f);
            c.fadeDuration = 0.05f;
            return c;
        }

        static void Link(Selectable s, Selectable up, Selectable down) =>
            s.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };

        // 화면 비율이 16:9가 아니면 남는 자리를 검게 덮습니다.
        static void BuildLetterbox(RectTransform stage)
        {
            var box = Layer("Letterbox", stage);
            const float Big = 3000f;
            Solid("Left", box, Color.black, -Big, -Big, Big, H + Big * 2);
            Solid("Right", box, Color.black, W, -Big, Big, H + Big * 2);
            Solid("Top", box, Color.black, 0, -Big, W, Big);
            Solid("Bottom", box, Color.black, 0, H, W, Big);
        }

        // ------------------------------------------------------------ 도우미

        static void BlankCamera()
        {
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
        }

        static Canvas NewCanvas(string name)
        {
            var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = events.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            module.deselectOnBackgroundClick = false;
            return canvas;
        }

        static RectTransform Child(string name, Transform parent)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
            return t;
        }

        static RectTransform Layer(string name, RectTransform parent)
        {
            var t = Child(name, parent);
            Stretch(t);
            return t;
        }

        static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform t, float x, float y, float w, float h)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            t.pivot = new Vector2(0.5f, 0.5f);
            t.sizeDelta = new Vector2(w, h);
            t.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2));
        }

        static RawImage Picture(string name, RectTransform parent, string file, float x, float y, float w, float h)
        {
            var t = Child(name, parent);
            Place(t, x, y, w, h);
            var image = t.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            if (file != null) image.texture = Texture(file);
            return image;
        }

        static Image Solid(string name, RectTransform parent, Color color, float x, float y, float w, float h)
        {
            var t = Child(name, parent);
            Place(t, x, y, w, h);
            var image = t.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(string name, RectTransform parent, string text, Font font, int size, float x, float y, float w, float h, TextAnchor anchor)
        {
            var t = Child(name, parent);
            Place(t, x, y, w, h);
            var label = t.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Ink;
            label.text = text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        static Texture2D Texture(string file) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file) ?? throw new Exception("그림이 없습니다: " + file);

        static Texture2D DotTexture(string name, int size, bool soft)
        {
            string path = Settings + name + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f) / (size / 2f);
                    float a = soft ? Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f) : Mathf.Clamp01((0.96f - r) * size / 4f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        static Material Material(string name, string shader, Action<Material> setup)
        {
            string path = Settings + name + ".mat";
            var found = Shader.Find(shader) ?? throw new Exception("셰이더가 없습니다: " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(found);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = found;
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Set(UnityEngine.Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = so.FindProperty(name) ?? throw new Exception($"{target.GetType().Name}에 {name} 칸이 없습니다.");
                if (value is Array items)
                {
                    p.arraySize = items.Length;
                    for (int i = 0; i < items.Length; i++)
                        p.GetArrayElementAtIndex(i).objectReferenceValue = (UnityEngine.Object)items.GetValue(i);
                }
                else if (value is int n) p.intValue = n;
                else if (value is Vector4 v) p.vector4Value = v;
                else p.objectReferenceValue = (UnityEngine.Object)value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
