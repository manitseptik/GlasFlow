using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#endif

namespace GlasFlow
{
    [DisallowMultipleComponent]
    public sealed class MuMaStudioIntro : MonoBehaviour
    {
        internal const string ScenePath = "Assets/Scenes/GlasFlowScene.unity";
        private const float FillTime = 2.05f;
        private const float HoldTime = 0.25f;
        private const float FadeTime = 0.40f;
        private const float GlyphHeight = 224f;
        private const float LetterSize = 212f;
        private const float TrackWidth = 476f;
        private const float TrackHeight = 54f;
        private const int WaveSlices = 10;

        private static readonly Color DarkPurple = new Color32(35, 18, 74, 255);
        private static readonly Color LightPurple = new Color32(74, 35, 122, 255);
        private static readonly Color Gold = new Color32(255, 200, 44, 255);
        private static readonly Color Pink = new Color32(255, 77, 109, 255);
        private static bool hasPlayedIntro;

        [SerializeField, HideInInspector] private TMP_FontAsset introFont;
        private readonly List<UnityEngine.Object> _runtimeObjects = new List<UnityEngine.Object>();
        private readonly List<FloatingLight> _lights = new List<FloatingLight>();
        private readonly RectTransform[,] _gelMasks = new RectTransform[2, WaveSlices];
        private CanvasGroup _group;
        private RectTransform _logo;
        private RectTransform _letterU;
        private RectTransform _letterA;
        private RectTransform _progress;
        private Image _finishSparkle;
        private EventSystem _eventSystem;
        private bool _previousNavigation;
        private bool _active;
        private float _startedAt = -1f;

        private struct FloatingLight
        {
            public Image Image;
            public Color Color;
            public float Phase;
            public float Speed;
            public float Drift;
            public bool IsSparkle;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            hasPlayedIntro = false;
            SceneManager.sceneLoaded -= StartForScene;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void WatchFirstScene() => SceneManager.sceneLoaded += StartForScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartForActiveScene() => StartForScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        private static void StartForScene(Scene scene, LoadSceneMode mode)
        {
            if (!scene.isLoaded || (scene.path != ScenePath && scene.name != "GlasFlowScene")) return;

            // Oyuncu derlemesinde font referansı sahnenin yalnızca derleme kopyasına gömülür.
            MuMaStudioIntro intro = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out intro)) break;
            }
            if (hasPlayedIntro)
            {
                if (intro != null && !intro._active) Destroy(intro.gameObject);
                return;
            }
            hasPlayedIntro = true;

            if (intro == null)
            {
                intro = NewRoot(scene);
#if UNITY_EDITOR
                intro.SetIntroFont(MuMaStudioIntroBuild.ResolveFont());
#endif
            }
            intro.Begin();
        }

        internal static MuMaStudioIntro NewRoot(Scene scene)
        {
            var root = new GameObject("MuMa Studio Intro", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, scene);
            return root.AddComponent<MuMaStudioIntro>();
        }

#if UNITY_EDITOR
        internal void SetIntroFont(TMP_FontAsset font) => introFont = font;
#endif

        private void Begin()
        {
            if (introFont == null) introFont = TMP_Settings.defaultFontAsset;
            if (introFont == null)
            {
                Destroy(gameObject);
                return;
            }

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            _group = gameObject.AddComponent<CanvasGroup>();

            RectTransform root = (RectTransform)transform;
            Image background = AddImage("Purple gradient", root, GradientBackground(), Color.white);
            Stretch(background.rectTransform);
            background.raycastTarget = true;

            Sprite bokeh = MakeSprite("Bokeh", 64, 64, (x, y) =>
            {
                float radius = new Vector2(x * 2f - 1f, y * 2f - 1f).magnitude;
                float alpha = Smooth(1f - radius);
                return WithAlpha(Color.white, alpha * alpha);
            });
            Sprite sparkle = MakeSprite("Sparkle", 64, 64, (x, y) =>
            {
                float dx = Mathf.Abs(x * 2f - 1f);
                float dy = Mathf.Abs(y * 2f - 1f);
                float cross = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
                return WithAlpha(Color.white, Smooth((1f - cross) * 6f));
            });
            MakeLights(root, bokeh, sparkle);

            RectTransform content = NewRect("Logo and progress", root);
            Place(content, new Vector2(0f, 45f), new Vector2(680f, 440f));
            _logo = NewRect("MuMa", content);
            Place(_logo, new Vector2(0f, 103f), new Vector2(604f, GlyphHeight));

            Material glass = new Material(introFont.material) { name = "MuMa glass lettering" };
            _runtimeObjects.Add(glass);
            glass.SetColor(ShaderUtilities.ID_FaceColor, new Color(0.91f, 0.83f, 1f, 0.15f));
            glass.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.96f, 0.91f, 1f, 0.78f));
            glass.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.15f);
            glass.EnableKeyword("OUTLINE_ON");

            MakeGelLetter(-214f, 0, Gold, new Color32(239, 135, 22, 255), glass);
            _letterU = MakeSolidLetter("u", -65f, Gold, new Color32(247, 154, 29, 255));
            MakeGelLetter(77f, 1, Pink, new Color32(220, 34, 86, 255), glass);
            _letterA = MakeSolidLetter("a", 221f, Pink, new Color32(231, 38, 92, 255));

            TextMeshProUGUI shadow = AddText("Studio shadow", content, "STUDIO", 36f, WithAlpha(DarkPurple, 0.75f));
            Place(shadow.rectTransform, new Vector2(1f, -13f), new Vector2(480f, 53f));
            shadow.characterSpacing = 22f;
            TextMeshProUGUI studio = AddText("Studio", content, "STUDIO", 36f, Color.white);
            Place(studio.rectTransform, new Vector2(0f, -10f), new Vector2(480f, 53f));
            studio.characterSpacing = shadow.characterSpacing;

            Sprite pill = MakeSprite("Rounded capsule", 64, 64, (x, y) =>
                WithAlpha(Color.white, Mathf.Clamp01((0.48f - new Vector2(x - 0.5f, y - 0.5f).magnitude) * 64f)),
                new Vector4(32f, 32f, 32f, 32f));
            MakeProgress(content, pill);

            _finishSparkle = AddImage("Logo glint", content, sparkle, Gold);
            Place(_finishSparkle.rectTransform, new Vector2(279f, 185f), new Vector2(77f, 77f));
            _active = true;
            Animate(0f);
            BlockMenuNavigation();
        }

        private void Update()
        {
            if (!_active) return;
            BlockMenuNavigation();
            if (_startedAt < 0f) _startedAt = Time.unscaledTime;
            float elapsed = Time.unscaledTime - _startedAt;
            Animate(elapsed);
            if (elapsed < FillTime + HoldTime + FadeTime) return;

            _group.blocksRaycasts = false;
            RestoreNavigation();
            _active = false;
            Destroy(gameObject);
        }

        private void Animate(float elapsed)
        {
            float progress = Smooth(elapsed / FillTime);
            _progress.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, TrackWidth * progress);
            _progress.gameObject.SetActive(progress > 0f);
            AnimateGel(0, Smooth((elapsed - 0.08f) / (FillTime - 0.08f)), elapsed);
            AnimateGel(1, Smooth((elapsed - 0.23f) / (FillTime - 0.23f)), elapsed);
            _letterU.localScale = Vector3.one * Pop((elapsed - 0.37f) / 0.44f);
            _letterA.localScale = Vector3.one * Pop((elapsed - 0.53f) / 0.44f);

            float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - FillTime) / HoldTime));
            _logo.localScale = Vector3.one * (1f + 0.055f * pulse);
            _finishSparkle.color = WithAlpha(Gold, Mathf.Max(0f, pulse));
            _finishSparkle.rectTransform.localScale = Vector3.one * (0.68f + pulse * 0.53f);
            _group.alpha = 1f - Smooth((elapsed - FillTime - HoldTime) / FadeTime);

            foreach (FloatingLight light in _lights)
            {
                float phase = light.Phase + elapsed * light.Speed;
                light.Image.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Sin(phase) * light.Drift, Mathf.Cos(phase * 0.83f) * light.Drift);
                float twinkle = 0.5f + 0.5f * Mathf.Sin(phase * 1.7f);
                if (light.IsSparkle) light.Image.rectTransform.localScale = Vector3.one * (0.72f + 0.28f * twinkle);
                light.Image.color = WithAlpha(light.Color, light.Color.a * (0.43f + 0.57f * twinkle));
            }
        }

        private void AnimateGel(int letter, float amount, float time)
        {
            float amplitude = 5f * Mathf.Sin(Mathf.PI * amount);
            for (int i = 0; i < WaveSlices; i++)
            {
                float wave = Mathf.Sin(i * 0.62f - time * 5.8f + letter);
                float surface = Mathf.Clamp(amount * GlyphHeight + amplitude * wave, 0f, GlyphHeight);
                _gelMasks[letter, i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, surface);
            }
        }

        private void MakeGelLetter(float x, int index, Color tint, Color bottom, Material glass)
        {
            const float width = 186f;
            RectTransform cell = NewRect("Gel M " + (index + 1), _logo);
            Place(cell, new Vector2(x, 0f), new Vector2(width, GlyphHeight));

            TextMeshProUGUI outline = AddText("Glass", cell, "M", LetterSize, Color.white);
            outline.fontSharedMaterial = glass;
            Stretch(outline.rectTransform);

            float sliceWidth = width / WaveSlices;
            for (int i = 0; i < WaveSlices; i++)
            {
                RectTransform mask = NewRect("Wave slice", cell);
                Vector2 bottomLeft = Vector2.zero;
                mask.anchorMin = mask.anchorMax = mask.pivot = bottomLeft;
                mask.anchoredPosition = new Vector2(i * sliceWidth, 0f);
                mask.sizeDelta = new Vector2(sliceWidth, 0f);
                mask.gameObject.AddComponent<RectMask2D>();
                _gelMasks[index, i] = mask;

                TextMeshProUGUI fill = AddText("Gel", mask, "M", LetterSize, Color.white);
                RectTransform rect = fill.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = bottomLeft;
                rect.anchoredPosition = new Vector2(-i * sliceWidth, 0f);
                rect.sizeDelta = new Vector2(width, GlyphHeight);
                ApplyGradient(fill, Color.Lerp(tint, Color.white, 0.21f), bottom);
            }
        }

        private RectTransform MakeSolidLetter(string letter, float x, Color tint, Color bottom)
        {
            TextMeshProUGUI text = AddText(letter, _logo, letter, LetterSize, Color.white);
            Place(text.rectTransform, new Vector2(x, 0f), new Vector2(142f, GlyphHeight));
            ApplyGradient(text, tint, bottom);
            return text.rectTransform;
        }

        private void MakeProgress(RectTransform content, Sprite pill)
        {
            Image shell = AddImage("Glass frame", content, pill, new Color(0.92f, 0.84f, 1f, 0.62f));
            shell.type = Image.Type.Sliced;
            Place(shell.rectTransform, new Vector2(0f, -127f), new Vector2(TrackWidth + 8f, TrackHeight + 8f));
            Image track = AddImage("Glass track", shell.rectTransform, pill, new Color32(49, 25, 82, 255));
            track.type = Image.Type.Sliced;
            Place(track.rectTransform, Vector2.zero, new Vector2(TrackWidth, TrackHeight));

            Image fillMask = AddImage("Rounded fill", track.rectTransform, pill, Color.white);
            fillMask.type = Image.Type.Sliced;
            _progress = fillMask.rectTransform;
            Vector2 left = new Vector2(0f, 0.5f);
            _progress.anchorMin = _progress.anchorMax = _progress.pivot = left;
            _progress.sizeDelta = new Vector2(0f, TrackHeight);
            fillMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            Sprite gradient = MakeSprite("Pink to gold", 96, 24, (x, y) =>
                Color.Lerp(Color.Lerp(Pink, Gold, x), Color.white, 0.21f * y * y));
            Image fill = AddImage("Progress gradient", _progress, gradient, Color.white);
            fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = fill.rectTransform.pivot = left;
            fill.rectTransform.sizeDelta = new Vector2(TrackWidth, TrackHeight);

            TextMeshProUGUI shadow = AddText("Loading shadow", shell.rectTransform, "Yükleniyor...", 29f,
                new Color(0.24f, 0.08f, 0.25f, 0.92f));
            Place(shadow.rectTransform, new Vector2(0f, -2f), new Vector2(TrackWidth, TrackHeight));
            TextMeshProUGUI loading = AddText("Loading", shell.rectTransform, "Yükleniyor...", 29f, Color.white);
            Place(loading.rectTransform, Vector2.zero, new Vector2(TrackWidth, TrackHeight));
        }

        private void MakeLights(RectTransform root, Sprite bokeh, Sprite sparkle)
        {
            var random = new System.Random(1528);
            for (int i = 0; i < 26; i++)
            {
                bool star = i >= 13;
                float x = Mathf.Lerp(0.025f, 0.975f, (float)random.NextDouble());
                float y = Mathf.Lerp(0.06f, 0.94f, (float)random.NextDouble());
                float size = Mathf.Lerp(star ? 19f : 95f, star ? 46f : 260f, (float)random.NextDouble());
                Color color = star ? WithAlpha(Gold, 0.73f)
                    : WithAlpha(new Color32(205, 159, 255, 255), 0.23f);
                Image light = AddImage(star ? "Gold sparkle" : "Bokeh", root, star ? sparkle : bokeh, color);
                light.rectTransform.anchorMin = light.rectTransform.anchorMax = new Vector2(x, y);
                light.rectTransform.sizeDelta = Vector2.one * size;
                _lights.Add(new FloatingLight
                {
                    Image = light,
                    Color = color,
                    Phase = (float)random.NextDouble() * 2f * Mathf.PI,
                    Speed = star ? 1.7f : 0.65f,
                    Drift = star ? 12f : 24f,
                    IsSparkle = star
                });
            }
        }

        private Sprite GradientBackground() => MakeSprite("Purple background", 96, 144, (x, y) =>
        {
            float vertical = Smooth(1f - Mathf.Abs(y * 2f - 1f));
            float vignette = 1f - 0.30f * Mathf.Pow(Mathf.Abs(x * 2f - 1f), 2f);
            return Color.Lerp(DarkPurple, LightPurple, vertical * vignette);
        });

        private void BlockMenuNavigation()
        {
            if (_eventSystem != null || EventSystem.current == null) return;
            _eventSystem = EventSystem.current;
            _previousNavigation = _eventSystem.sendNavigationEvents;
            _eventSystem.sendNavigationEvents = false;
        }

        private void RestoreNavigation()
        {
            if (_eventSystem == null) return;
            _eventSystem.sendNavigationEvents = _previousNavigation;
            _eventSystem = null;
        }

        private void OnDisable() => RestoreNavigation();

        private void OnDestroy()
        {
            foreach (UnityEngine.Object runtimeObject in _runtimeObjects)
            {
                if (runtimeObject == null) continue;
#if UNITY_EDITOR
                if (AssetDatabase.Contains(runtimeObject)) continue;
#endif
                Destroy(runtimeObject);
            }
        }

        private Sprite MakeSprite(string name, int width, int height, Func<float, float, Color> sample,
            Vector4 border = default)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = sample((x + 0.5f) / width, (y + 0.5f) / height);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * 0.5f,
                100f, 0, SpriteMeshType.FullRect, border);
            _runtimeObjects.Add(sprite);
            _runtimeObjects.Add(texture);
            return sprite;
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image AddImage(string name, RectTransform parent, Sprite sprite, Color color)
        {
            Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI AddText(string name, RectTransform parent, string value, float size, Color color)
        {
            TextMeshProUGUI text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = introFont;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void ApplyGradient(TextMeshProUGUI text, Color top, Color bottom)
        {
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Pop(float t)
        {
            float offset = Mathf.Clamp01(t) - 1f;
            return 1f + offset * offset * (2.4f * offset + 1.4f);
        }
    }

#if UNITY_EDITOR
    public sealed class MuMaStudioIntroBuild : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != MuMaStudioIntro.ScenePath) return;
            TMP_FontAsset font = ResolveFont();
            if (font == null)
                throw new BuildFailedException("MuMa Studio Intro: GlasFlow_TurkishSDF bulunamadı.");
            MuMaStudioIntro.NewRoot(scene).SetIntroFont(font);
        }

        internal static TMP_FontAsset ResolveFont() =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GlasFlowGenerated/Fonts/GlasFlow_TurkishSDF.asset");
    }
#endif
}
