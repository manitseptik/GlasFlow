using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GlasFlow
{
    /// <summary>
    /// GlasFlow'un tüm ekranlarını (Ana Menü, 10 Şehir Seçimi, 100'lü Bölüm Grid'i,
    /// Ayarlar, Oynanış HUD ve Bölüm Sonu Kutlama Paneli) yöneten merkezi arayüz kontrolcüsü.
    /// Tüm ikonlar sıfır font uyarısı için prosedürel Sprite olarak kullanılır.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        [Header("Ana Ekran Panelleri")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject citiesPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject gameplayHudPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject completionPanel;

        [Header("Ana Menü Elemanları")]
        [SerializeField] private TextMeshProUGUI menuTotalStarsText;
        [SerializeField] private TextMeshProUGUI menuTotalCoinsText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button menuCitiesButton;
        [SerializeField] private Button menuSettingsButton;

        [Header("Ayarlar Paneli")]
        [SerializeField] private Button settingsCloseButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private TextMeshProUGUI soundToggleLabel;
        [SerializeField] private Image soundToggleBg;
        [SerializeField] private Button hapticsToggleButton;
        [SerializeField] private TextMeshProUGUI hapticsToggleLabel;
        [SerializeField] private Image hapticsToggleBg;

        [Header("Şehir Seçim Paneli")]
        [SerializeField] private Transform cityListContainer;
        [SerializeField] private TextMeshProUGUI citiesTotalStarsText;
        [SerializeField] private Button citiesBackButton;

        [Header("100'lü Bölüm Seçim Paneli")]
        [SerializeField] private TextMeshProUGUI levelSelectCityTitle;
        [SerializeField] private TextMeshProUGUI levelSelectCityStarsText;
        [SerializeField] private Transform levelGridContainer;
        [SerializeField] private Button levelSelectBackButton;

        [Header("Oynanış Üst HUD")]
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button hudHomeButton;

        [Header("TARGET (Hedef Kavanoz) Önizlemesi")]
        [SerializeField] private RectTransform targetLayerContainer;

        [Header("Alt Döküm Butonları")]
        [SerializeField] private PourHoldButton[] pourButtons = new PourHoldButton[3];
        [SerializeField] private Image fillProgressBar;

        [Header("Seviye Sonu Kutlama Paneli")]
        [SerializeField] private CanvasGroup completionCanvasGroup;
        [SerializeField] private TextMeshProUGUI matchPercentText;
        [SerializeField] private TextMeshProUGUI rewardCoinText;
        [SerializeField] private Image[] starImages = new Image[3];
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button completionCitiesButton;

        [Header("Paylaşılan Sprite & Font Varlıkları")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite starSprite;
        [SerializeField] private Sprite lockSprite;
        [SerializeField] private TMP_FontAsset uiFont;

        [Header("Renk Ayarları")]
        [SerializeField] private Color activeStarColor = new Color(1.00f, 0.90f, 0.50f);   // #FFE57F
        [SerializeField] private Color activeStarGold = new Color(1.00f, 0.72f, 0.00f);    // #FFB800
        [SerializeField] private Color inactiveStarColor = new Color(0.76f, 0.78f, 0.86f, 0.45f);
        [SerializeField] private Color toggleOnColor = new Color(0.14f, 0.80f, 0.54f);
        [SerializeField] private Color toggleOffColor = new Color(0.68f, 0.68f, 0.76f);

        // Olaylar
        public Action OnPlayClicked;
        public Action OnOpenCitiesClicked;
        public Action<int> OnCitySelected;
        public Action<int, int> OnLevelSelected;
        public Action OnNextLevelClicked;
        public Action OnResetLevelClicked;
        public Action OnReturnToMenuClicked;

        private readonly List<GameObject> _targetLayerObjects = new List<GameObject>();
        private readonly List<GameObject> _spawnedCityCards = new List<GameObject>();
        private readonly List<GameObject> _spawnedLevelCells = new List<GameObject>();
        private Coroutine _celebrationAnimRoutine;
        private int _lastStars = 0;

        private void Awake()
        {
            BindButton(playButton, () => { ClickSfx(); OnPlayClicked?.Invoke(); });
            BindButton(menuCitiesButton, () => { ClickSfx(); OnOpenCitiesClicked?.Invoke(); });
            BindButton(menuSettingsButton, () => { ClickSfx(); OpenSettings(); });
            BindButton(settingsCloseButton, () => { ClickSfx(); CloseSettings(); });
            BindButton(soundToggleButton, ToggleSound);
            BindButton(hapticsToggleButton, ToggleHaptics);

            BindButton(citiesBackButton, () => { ClickSfx(); OnReturnToMenuClicked?.Invoke(); });
            BindButton(levelSelectBackButton, () => { ClickSfx(); OnOpenCitiesClicked?.Invoke(); });

            BindButton(nextLevelButton, () =>
            {
                ClickSfx();
                if (_lastStars <= 0) OnResetLevelClicked?.Invoke();
                else OnNextLevelClicked?.Invoke();
            });
            BindButton(completionCitiesButton, () => { ClickSfx(); OnOpenCitiesClicked?.Invoke(); });
            BindButton(resetButton, () => { ClickSfx(); OnResetLevelClicked?.Invoke(); });
            BindButton(hudHomeButton, () => { ClickSfx(); OnReturnToMenuClicked?.Invoke(); });

            if (settingsPanel != null) settingsPanel.SetActive(false);
            HideCompletionPanelImmediate();
        }

        private void BindButton(Button btn, Action callback)
        {
            if (btn != null)
            {
                btn.onClick.AddListener(() => callback?.Invoke());
            }
        }

        private void ClickSfx()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayMenuClick();
        }

        public void SetScreenState(GameScreenState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameScreenState.MainMenu);
            if (citiesPanel != null) citiesPanel.SetActive(state == GameScreenState.Cities);
            if (state == GameScreenState.Cities) PopulateCitiesList();
            if (levelSelectPanel != null) levelSelectPanel.SetActive(state == GameScreenState.LevelSelect);
            if (gameplayHudPanel != null) gameplayHudPanel.SetActive(state == GameScreenState.Playing || state == GameScreenState.Completed);

            if (state != GameScreenState.Completed)
            {
                HideCompletionPanelImmediate();
            }

            if (state == GameScreenState.MainMenu)
            {
                RefreshMainMenuStats();
            }
        }

        public void RefreshMainMenuStats()
        {
            int totalStars = SaveManager.Instance != null ? SaveManager.Instance.GetTotalStars() : 0;
            int totalCoins = SaveManager.Instance != null ? SaveManager.Instance.TotalCoins : 0;

            if (menuTotalStarsText != null) menuTotalStarsText.text = totalStars.ToString();
            if (menuTotalCoinsText != null) menuTotalCoinsText.text = totalCoins.ToString();
        }

        public void OpenSettings()
        {
            RefreshSettingsUI();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void ToggleSound()
        {
            if (SaveManager.Instance == null) return;
            bool next = !SaveManager.Instance.SoundEnabled;
            SaveManager.Instance.SetSoundEnabled(next);
            RefreshSettingsUI();
            if (next) ClickSfx();
        }

        private void ToggleHaptics()
        {
            ClickSfx();
            if (SaveManager.Instance == null) return;
            bool next = !SaveManager.Instance.HapticsEnabled;
            SaveManager.Instance.SetHapticsEnabled(next);
            RefreshSettingsUI();
        }

        private void RefreshSettingsUI()
        {
            bool soundOn = SaveManager.Instance == null || SaveManager.Instance.SoundEnabled;
            bool hapticsOn = SaveManager.Instance == null || SaveManager.Instance.HapticsEnabled;

            if (soundToggleLabel != null) soundToggleLabel.text = soundOn ? "AÇIK" : "KAPALI";
            if (soundToggleBg != null) soundToggleBg.color = soundOn ? toggleOnColor : toggleOffColor;

            if (hapticsToggleLabel != null) hapticsToggleLabel.text = hapticsOn ? "AÇIK" : "KAPALI";
            if (hapticsToggleBg != null) hapticsToggleBg.color = hapticsOn ? toggleOnColor : toggleOffColor;
        }

        private Sprite mapRounded;
        private Sprite mapCircle;
        private Texture2D mapRoundedTexture;
        private Texture2D mapCircleTexture;

        private Sprite MakeMapShape(bool circle, out Texture2D texture)
        {
            const int n = 64;
            texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Abs(x + .5f - n * .5f);
                    float dy = Mathf.Abs(y + .5f - n * .5f);
                    float distance = circle ? Mathf.Sqrt(dx * dx + dy * dy) - 30f
                        : new Vector2(Mathf.Max(0, dx - 20f), Mathf.Max(0, dy - 20f)).magnitude - 11f;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(.5f - distance)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f,.5f), 100f,
                0, SpriteMeshType.FullRect, circle ? Vector4.zero : new Vector4(16,16,16,16));
        }

        private void OnDestroy()
        {
            if (mapRounded != null && mapRounded != roundedSprite) Destroy(mapRounded);
            if (mapCircle != null && mapCircle != circleSprite) Destroy(mapCircle);
            if (skySprite != null) Destroy(skySprite);
            if (skyTexture != null) Destroy(skyTexture);
            if (mapStar != null && mapStar != starSprite) Destroy(mapStar);
            if (starTexture != null) Destroy(starTexture);
            if (mapRoundedTexture != null) Destroy(mapRoundedTexture);
            if (mapCircleTexture != null) Destroy(mapCircleTexture);
        }

        private Sprite skySprite;
        private Texture2D skyTexture;
        private Sprite mapStar;
        private Texture2D starTexture;
        private RectTransform pulseCard;

        private Sprite MakeSky()
        {
            const int w = 512, h = 512;
            skyTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            skyTexture.wrapMode = TextureWrapMode.Clamp;
            Color deep = new Color32(33, 99, 179, 255);
            Color aqua = new Color32(49, 203, 211, 255);
            Color sky = new Color32(142, 118, 234, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w-1), v = y / (float)(h-1);
                    Color c = v < .52f ? Color.Lerp(deep, aqua, v / .52f)
                        : Color.Lerp(aqua, sky, (v-.52f)/.48f);
                    float wave = .20f + .025f * Mathf.Sin(u*20f) + .025f * Mathf.Sin(u*9f);
                    float band = Mathf.Clamp01(1f - Mathf.Abs(v-wave)*65f);
                    c = Color.Lerp(c, new Color(.65f,.95f,1f), band*.22f);
                    float noise = Mathf.PerlinNoise(u*9f+3f,v*12f+8f);
                    float cloud = Mathf.Clamp01((noise-.60f)*5f) *
                        Mathf.Clamp01(1f-Mathf.Abs(v-.80f)*5f);
                    c = Color.Lerp(c, Color.white, cloud*.38f);
                    float bokeh = Mathf.PerlinNoise(u*48f+18f,v*45f+2f);
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01((bokeh-.76f)*5f)*.25f);
                    c.a = 1f;
                    skyTexture.SetPixel(x,y,c);
                }
            skyTexture.Apply();
            return Sprite.Create(skyTexture, new Rect(0,0,w,h), new Vector2(.5f,.5f));
        }

        private Sprite MakeStar()
        {
            const int n = 64;
            starTexture = new Texture2D(n,n,TextureFormat.RGBA32,false);
            Vector2[] points = new Vector2[10];
            for (int i=0;i<10;i++)
            {
                float angle = Mathf.PI*.5f + i*Mathf.PI/5f;
                points[i] = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * (i%2==0 ? 29f : 14f);
            }
            for (int y=0;y<n;y++)
                for (int x=0;x<n;x++)
                {
                    Vector2 p = new Vector2(x+.5f-n*.5f,y+.5f-n*.5f);
                    bool inside=false;
                    for (int i=0,j=9;i<10;j=i++)
                        if ((points[i].y>p.y)!=(points[j].y>p.y) &&
                            p.x < (points[j].x-points[i].x)*(p.y-points[i].y)/(points[j].y-points[i].y)+points[i].x)
                            inside=!inside;
                    starTexture.SetPixel(x,y,new Color(1,1,1,inside?1:0));
                }
            starTexture.Apply();
            return Sprite.Create(starTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f));
        }

        private void Update()
        {
            if (pulseCard != null)
                pulseCard.localScale = Vector3.one * (1.08f + .018f * Mathf.Sin(Time.unscaledTime * 2.2f));
        }
        private ScrollRect cityScroll;
        private RectTransform cityContent;
        private Coroutine focusRoutine;
        private int focusIndex;
        private static readonly Color MapBg = new Color32(43, 35, 64, 245);
        private static readonly Color MapLocked = new Color32(75, 62, 110, 255);
        private static readonly Color MapGold = new Color32(255, 209, 102, 255);
        private static readonly Color MapPink = new Color32(255, 77, 141, 255);
        private static readonly Color MapMuted = new Color32(108, 91, 142, 255);

        private void EnsureCityMap()
        {
            if (cityScroll != null || citiesPanel == null) return;
            mapRounded = roundedSprite != null ? roundedSprite : MakeMapShape(false, out mapRoundedTexture);
            mapCircle = circleSprite != null ? circleSprite : MakeMapShape(true, out mapCircleTexture);
            Image bg = citiesPanel.GetComponent<Image>();
            if (bg == null) bg = citiesPanel.AddComponent<Image>();
            bg.sprite = null;
            if (skySprite == null) skySprite = MakeSky();
            mapStar = starSprite != null ? starSprite : MakeStar();
            bg.type = Image.Type.Simple;
            bg.sprite = skySprite;
            bg.color = Color.white;
            if (cityListContainer != null && cityListContainer != citiesPanel.transform)
                cityListContainer.gameObject.SetActive(false);
            GameObject view = new GameObject("CityMapViewport", typeof(RectTransform),
                typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            view.transform.SetParent(citiesPanel.transform, false);
            view.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform vr = view.GetComponent<RectTransform>();
            vr.anchorMin = new Vector2(0f, 0f);
            vr.anchorMax = new Vector2(1f, 0.88f);
            vr.offsetMin = vr.offsetMax = Vector2.zero;
            view.GetComponent<Image>().color = Color.clear;
            GameObject content = new GameObject("CityMapContent", typeof(RectTransform));
            content.transform.SetParent(vr, false);
            cityContent = content.GetComponent<RectTransform>();
            cityContent.anchorMin = cityContent.anchorMax = new Vector2(0, 0.5f);
            cityContent.pivot = new Vector2(0, 0.5f);
            cityContent.anchoredPosition = Vector2.zero;
            cityScroll = view.GetComponent<ScrollRect>();
            cityScroll.viewport = vr;
            cityScroll.content = cityContent;
            cityScroll.horizontal = true;
            cityScroll.vertical = false;
            cityScroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private void PlaceCityItem(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private void CityCardArea(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public void PopulateCitiesList()
        {
            if (CityManager.Instance == null || citiesPanel == null) return;
            EnsureCityMap();
            if (cityContent == null) return;
            foreach (GameObject old in _spawnedCityCards)
                if (old != null) { old.SetActive(false); Destroy(old); }
            _spawnedCityCards.Clear();
            int total = SaveManager.Instance != null ? SaveManager.Instance.GetTotalStars() : 0;
            if (citiesTotalStarsText != null)
            {
                citiesTotalStarsText.text = total.ToString();
                Transform existing = citiesTotalStarsText.transform.Find("MapStarIcon");
                if (existing == null)
                {
                    GameObject icon = CreateUIImage("MapStarIcon", citiesTotalStarsText.transform, mapStar, MapGold);
                    RectTransform r = icon.GetComponent<RectTransform>();
                    r.anchorMin = r.anchorMax = new Vector2(0, .5f);
                    r.anchoredPosition = new Vector2(-18, 0);
                    r.sizeDelta = new Vector2(26,26);
                }
            }
            IReadOnlyList<CityDefinition> cities = CityManager.Instance.Cities;
            const float spacing = 450f;
            Vector2[] positions = new Vector2[cities.Count];
            pulseCard = null;
            focusIndex = 0;
            for (int i = 0; i < cities.Count; i++)
            {
                positions[i] = new Vector2(230 + i * spacing, Mathf.Sin(i * 1.15f) * 125);
                if (total >= cities[i].requiredStars) focusIndex = i;
            }
            cityContent.sizeDelta = new Vector2(Mathf.Max(330, cities.Count * spacing + 10), 540);
            for (int i = 1; i < cities.Count; i++)
            {
                bool open = total >= cities[i].requiredStars;
                for (int d = 1; d < 24; d++)
                {
                    float t = d / 24f;
                    Vector2 pos = Vector2.Lerp(positions[i-1], positions[i], t);
                    if (pos.x - positions[i-1].x < 185 || positions[i].x - pos.x < 185) continue;
                    pos.y += Mathf.Sin(t * Mathf.PI) * 32;
                    GameObject shadow = CreateUIImage("PathShadow", cityContent, mapCircle, new Color(.10f,.20f,.40f,.45f));
                    PlaceCityItem(shadow.GetComponent<RectTransform>(), pos + new Vector2(0,-6), new Vector2(26,22));
                    _spawnedCityCards.Add(shadow);
                    GameObject dot = CreateUIImage("PathStone", cityContent, mapCircle, open ? MapGold : new Color(.92f,.88f,1f,.65f));
                    PlaceCityItem(dot.GetComponent<RectTransform>(), pos, new Vector2(26,22));
                    _spawnedCityCards.Add(dot);
                }
            }
            for (int i = 0; i < cities.Count; i++)
            {
                CityDefinition city = cities[i];
                bool open = total >= city.requiredStars;
                int stars = SaveManager.Instance != null ? SaveManager.Instance.GetCityStars(city.cityIndex) : 0;
                GameObject card = CreateMapCityCard(city, open, i == focusIndex, stars);
                PlaceCityItem(card.GetComponent<RectTransform>(), positions[i], new Vector2(340, 260));
                _spawnedCityCards.Add(card);
            }
            if (citiesPanel.activeInHierarchy) ScheduleCityFocus();
        }

        private GameObject CreateMapCityCard(CityDefinition city, bool open, bool active, int stars)
        {
            GameObject card = new GameObject("CityCard_" + city.cityIndex, typeof(RectTransform),
                typeof(Image), typeof(Button));
            card.transform.SetParent(cityContent, false);
            Image border = card.GetComponent<Image>();
            border.sprite = mapRounded;
            border.type = Image.Type.Sliced;
            border.color = open ? MapGold : new Color(.78f,.70f,1f);
            Shadow shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color(.10f,.15f,.36f,.55f);
            shadow.effectDistance = new Vector2(0,-10);
            Button button = card.GetComponent<Button>();
            button.interactable = open;
            button.transition = Selectable.Transition.None;
            GameObject face = CreateUIImage("CardFace", card.transform, mapRounded,
                open ? new Color(1f,.96f,.86f) : new Color(.46f,.35f,.72f));
            CityCardArea(face.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            RectTransform faceRect = face.GetComponent<RectTransform>();
            faceRect.offsetMin = new Vector2(6,6);
            faceRect.offsetMax = new Vector2(-6,-6);
            if (active) pulseCard = card.GetComponent<RectTransform>();
            Color ink = open ? new Color(.20f,.14f,.30f) : Color.white;
            GameObject badge = CreateUIImage("NumberBadge", face.transform, mapCircle, open ? MapGold : MapPink);
            CityCardArea(badge.GetComponent<RectTransform>(), new Vector2(.40f,.76f), new Vector2(.60f,.98f));
            TextMeshProUGUI number = CreateTMP("Number", badge.transform, (city.cityIndex+1).ToString(),
                24, new Color(.20f,.14f,.30f), TextAlignmentOptions.Center);
            CityCardArea(number.rectTransform, Vector2.zero, Vector2.one);
            if (!open)
            {
                if (lockSprite != null)
                {
                    GameObject lk = CreateUIImage("Lock", face.transform, lockSprite, Color.white);
                    CityCardArea(lk.GetComponent<RectTransform>(), new Vector2(.83f,.78f), new Vector2(.94f,.94f));
                }
                else
                {
                    GameObject arch = CreateUIImage("LockShackle", face.transform, mapCircle, Color.white);
                    CityCardArea(arch.GetComponent<RectTransform>(), new Vector2(.85f,.84f), new Vector2(.92f,.97f));
                    GameObject hole = CreateUIImage("ShackleOpening", arch.transform, mapCircle, new Color(.46f,.35f,.72f));
                    CityCardArea(hole.GetComponent<RectTransform>(), new Vector2(.22f,.20f), new Vector2(.78f,.80f));
                    GameObject body = CreateUIImage("LockBody", face.transform, mapRounded, Color.white);
                    CityCardArea(body.GetComponent<RectTransform>(), new Vector2(.83f,.78f), new Vector2(.94f,.88f));
                }
            }
            TextMeshProUGUI name = CreateTMP("CityName", face.transform, city.cityName, 38, ink, TextAlignmentOptions.Center);
            name.enableAutoSizing = true;
            name.fontSizeMin = 22;
            name.fontSizeMax = 38;
            name.enableWordWrapping = false;
            CityCardArea(name.rectTransform, new Vector2(.05f,.48f), new Vector2(.95f,.75f));
            for (int i=0;i<3;i++)
            {
                Color color = city.primaryPalette != null && i < city.primaryPalette.Length ? city.primaryPalette[i] : Color.white;
                GameObject rim = CreateUIImage("BeadRim", face.transform, mapCircle, open ? MapGold : new Color(.83f,.75f,1f));
                RectTransform r = rim.GetComponent<RectTransform>();
                r.anchorMin = r.anchorMax = new Vector2(.5f,.39f);
                r.sizeDelta = new Vector2(36,36);
                r.anchoredPosition = new Vector2((i-1)*48,0);
                GameObject bead = CreateUIImage("Bead", rim.transform, mapCircle, color);
                RectTransform br = bead.GetComponent<RectTransform>();
                CityCardArea(br, new Vector2(.13f,.13f), new Vector2(.87f,.87f));
                GameObject shine = CreateUIImage("Shine", bead.transform, mapCircle, new Color(1,1,1,.65f));
                CityCardArea(shine.GetComponent<RectTransform>(), new Vector2(.17f,.56f), new Vector2(.43f,.82f));
            }
            GameObject star = CreateUIImage("Star", face.transform, mapStar, MapGold);
            CityCardArea(star.GetComponent<RectTransform>(), new Vector2(.32f,.16f), new Vector2(.42f,.28f));
            TextMeshProUGUI score = CreateTMP("Stars", face.transform, open ? stars + "/300" : city.requiredStars.ToString(),
                25, ink, TextAlignmentOptions.Left);
            CityCardArea(score.rectTransform, new Vector2(.45f,.15f), new Vector2(.84f,.29f));
            if (open)
            {
                GameObject track = CreateUIImage("Progress", face.transform, mapRounded, new Color(.67f,.54f,.73f));
                CityCardArea(track.GetComponent<RectTransform>(), new Vector2(.08f,.05f), new Vector2(.92f,.12f));
                GameObject fill = CreateUIImage("Fill", track.transform, mapRounded, MapGold);
                CityCardArea(fill.GetComponent<RectTransform>(), Vector2.zero, new Vector2(Mathf.Clamp01(stars/300f),1));
                int index = city.cityIndex;
                button.onClick.AddListener(() => { ClickSfx(); OnCitySelected?.Invoke(index); });
            }
            return card;
        }
        private void ScheduleCityFocus()
        {
            if (focusRoutine != null) StopCoroutine(focusRoutine);
            focusRoutine = StartCoroutine(FocusCityAfterLayout());
        }

        private IEnumerator FocusCityAfterLayout()
        {
            yield return null;
            if (cityScroll != null && cityContent != null)
            {
                Canvas.ForceUpdateCanvases();
                cityScroll.StopMovement();
                float width = cityScroll.viewport.rect.width;
                float available = cityContent.rect.width - width;
                cityScroll.horizontalNormalizedPosition = available > 0
                    ? Mathf.Clamp01((230 + focusIndex * 450 - width * .5f) / available) : 0;
            }
            focusRoutine = null;
        }
        public void PopulateLevelGrid(CityDefinition city)
        {
            if (levelGridContainer == null || city == null) return;

            for (int i = _spawnedLevelCells.Count - 1; i >= 0; i--)
            {
                if (_spawnedLevelCells[i] != null) Destroy(_spawnedLevelCells[i]);
            }
            _spawnedLevelCells.Clear();

            if (levelSelectCityTitle != null) levelSelectCityTitle.text = city.cityName;

            int cityStars = SaveManager.Instance != null ? SaveManager.Instance.GetCityStars(city.cityIndex) : 0;
            if (levelSelectCityStarsText != null) levelSelectCityStarsText.text = $"{cityStars}/300";

            int highestUnlocked = SaveManager.Instance != null ? SaveManager.Instance.GetHighestUnlockedLevel(city.cityIndex) : 1;

            for (int lvl = 1; lvl <= SaveManager.LevelsPerCity; lvl++)
            {
                bool unlocked = lvl <= highestUnlocked;
                int stars = SaveManager.Instance != null ? SaveManager.Instance.GetLevelStars(city.cityIndex, lvl) : 0;
                GameObject cell = CreateLevelCell(city, lvl, unlocked, stars);
                _spawnedLevelCells.Add(cell);
            }
        }

        private GameObject CreateLevelCell(CityDefinition city, int levelNumber, bool unlocked, int stars)
        {
            GameObject cell = new GameObject($"LevelCell_{levelNumber}", typeof(RectTransform), typeof(Image), typeof(Button));
            cell.transform.SetParent(levelGridContainer, false);

            Image bg = cell.GetComponent<Image>();
            bg.sprite = roundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = unlocked
                ? (stars == 3 ? Color.Lerp(Color.white, activeStarColor, 0.25f) : new Color(1f, 1f, 1f, 0.94f))
                : new Color(0.80f, 0.80f, 0.88f, 0.72f);

            TextMeshProUGUI numTmp = CreateTMP("Num", cell.transform, levelNumber.ToString(), 34f,
                unlocked ? new Color(0.18f, 0.15f, 0.28f) : new Color(0.45f, 0.44f, 0.54f), TextAlignmentOptions.Center);
            RectTransform nRt = numTmp.rectTransform;
            nRt.anchorMin = new Vector2(0f, 0.34f);
            nRt.anchorMax = new Vector2(1f, 0.92f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            if (unlocked)
            {
                float[] sx = { -32f, 0f, 32f };
                for (int s = 0; s < 3; s++)
                {
                    Color sc = s < stars ? activeStarGold : new Color(0.76f, 0.76f, 0.82f, 0.55f);
                    GameObject st = CreateUIImage($"S_{s}", cell.transform, starSprite, sc);
                    RectTransform stRt = st.GetComponent<RectTransform>();
                    stRt.anchorMin = new Vector2(0.5f, 0.22f);
                    stRt.anchorMax = new Vector2(0.5f, 0.22f);
                    stRt.anchoredPosition = new Vector2(sx[s], 0f);
                    stRt.sizeDelta = new Vector2(26f, 26f);
                }

                int capCity = city.cityIndex;
                int capLvl = levelNumber;
                cell.GetComponent<Button>().onClick.AddListener(() => { ClickSfx(); OnLevelSelected?.Invoke(capCity, capLvl); });
            }
            else
            {
                GameObject lk = CreateUIImage("Lock", cell.transform, lockSprite, new Color(0.42f, 0.40f, 0.52f, 0.85f));
                RectTransform lRt = lk.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.5f, 0.22f);
                lRt.anchorMax = new Vector2(0.5f, 0.22f);
                lRt.sizeDelta = new Vector2(26f, 26f);
                cell.GetComponent<Button>().interactable = false;
            }

            return cell;
        }

        public void SetupLevelUI(LevelDefinition level, int totalCoins)
        {
            if (level == null) return;
            HideCompletionPanelImmediate();

            if (levelText != null)
            {
                levelText.text = $"{level.cityIndex + 1}-{level.levelNumber}";
            }

            if (coinText != null)
            {
                coinText.text = totalCoins.ToString();
            }

            if (fillProgressBar != null)
            {
                fillProgressBar.fillAmount = 0f;
            }

            if (pourButtons != null)
            {
                for (int i = 0; i < pourButtons.Length; i++)
                {
                    if (pourButtons[i] != null && level.palette != null && i < level.palette.Length)
                    {
                        pourButtons[i].SetButtonColor(level.palette[i]);
                    }
                }
            }

            RebuildTargetPreview(level);
        }

        public void UpdateFillIndicator(float progress)
        {
            if (fillProgressBar != null)
            {
                fillProgressBar.fillAmount = Mathf.Clamp01(progress);
            }
        }

        private void RebuildTargetPreview(LevelDefinition level)
        {
            if (targetLayerContainer == null) return;

            for (int i = _targetLayerObjects.Count - 1; i >= 0; i--)
            {
                if (_targetLayerObjects[i] != null) Destroy(_targetLayerObjects[i]);
            }
            _targetLayerObjects.Clear();

            if (level.targetLayers == null || level.targetLayers.Length == 0) return;

            float totalRatio = 0f;
            for (int i = 0; i < level.targetLayers.Length; i++)
            {
                totalRatio += Mathf.Max(0.01f, level.targetLayers[i].fillRatio);
            }

            float cursorY = 0f;
            for (int i = 0; i < level.targetLayers.Length; i++)
            {
                ResinLayerData layer = level.targetLayers[i];
                float normalizedHeight = Mathf.Max(0.01f, layer.fillRatio) / totalRatio;

                GameObject bar = new GameObject($"TargetLayer_{i}", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(targetLayerContainer, false);

                RectTransform rt = bar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, cursorY);
                rt.anchorMax = new Vector2(1f, Mathf.Min(1f, cursorY + normalizedHeight));
                rt.offsetMin = new Vector2(0f, 1.5f);
                rt.offsetMax = new Vector2(0f, -1.5f);

                Image img = bar.GetComponent<Image>();
                if (roundedSprite != null)
                {
                    img.sprite = roundedSprite;
                    img.type = Image.Type.Sliced;
                }
                img.color = (level.palette != null && layer.colorIndex < level.palette.Length)
                    ? level.palette[layer.colorIndex]
                    : Color.white;
                img.raycastTarget = false;

                GameObject sheen = CreateUIImage("Sheen", bar.transform, null, new Color(1f, 1f, 1f, 0.28f));
                RectTransform sheenRt = sheen.GetComponent<RectTransform>();
                sheenRt.anchorMin = new Vector2(0.08f, 0.12f);
                sheenRt.anchorMax = new Vector2(0.24f, 0.88f);
                sheenRt.offsetMin = Vector2.zero;
                sheenRt.offsetMax = Vector2.zero;

                cursorY += normalizedHeight;
                _targetLayerObjects.Add(bar);
            }
        }

        public void ShowCompletionPanel(MatchResult result, int newTotalCoins)
        {
            if (coinText != null) coinText.text = newTotalCoins.ToString();
            if (completionPanel == null) return;

            completionPanel.SetActive(true);
            if (_celebrationAnimRoutine != null) StopCoroutine(_celebrationAnimRoutine);
            _celebrationAnimRoutine = StartCoroutine(AnimateCompletionRoutine(result));
        }

        private IEnumerator AnimateCompletionRoutine(MatchResult result)
        {
            _lastStars = result.stars;
            if (nextLevelButton != null)
            {
                TextMeshProUGUI btnText = nextLevelButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = (result.stars > 0) ? "Sonraki Bölüm  →" : "Tekrar Dene";
                }
            }

            if (completionCanvasGroup != null) completionCanvasGroup.alpha = 0f;
            if (rewardCoinText != null) rewardCoinText.text = $"+{result.coinsEarned}";
            if (matchPercentText != null) matchPercentText.text = "MATCH %0";

            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                {
                    starImages[i].color = inactiveStarColor;
                    starImages[i].transform.localScale = Vector3.zero;
                }
            }

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4.2f;
                if (completionCanvasGroup != null) completionCanvasGroup.alpha = Mathf.Clamp01(t);
                yield return null;
            }

            float countDuration = 0.62f;
            float elapsed = 0f;
            while (elapsed < countDuration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / countDuration);
                float eased = 1f - Mathf.Pow(1f - p, 3f);
                int displayed = Mathf.RoundToInt(Mathf.Lerp(0, result.matchPercent, eased));
                if (matchPercentText != null) matchPercentText.text = $"MATCH %{displayed}";
                yield return null;
            }
            if (matchPercentText != null) matchPercentText.text = $"MATCH %{result.matchPercent}";

            for (int i = 0; i < starImages.Length; i++)
            {
                Image star = starImages[i];
                if (star == null) continue;

                bool earned = i < result.stars;
                star.color = earned ? activeStarGold : inactiveStarColor;

                if (earned && SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayStarChime(i);
                }

                float sTime = 0f;
                while (sTime < 1f)
                {
                    sTime += Time.deltaTime * 4.0f;
                    float scale = EvaluateElasticOut(Mathf.Clamp01(sTime));
                    star.transform.localScale = Vector3.one * scale;
                    yield return null;
                }
                star.transform.localScale = Vector3.one;
                yield return new WaitForSeconds(0.08f);
            }
        }

        private void HideCompletionPanelImmediate()
        {
            if (_celebrationAnimRoutine != null)
            {
                StopCoroutine(_celebrationAnimRoutine);
                _celebrationAnimRoutine = null;
            }
            if (completionPanel != null) completionPanel.SetActive(false);
        }

        private float EvaluateElasticOut(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * c4) + 1f;
        }

        private GameObject CreateUIImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (uiFont != null) tmp.font = uiFont;
            return tmp;
        }
    }
}
