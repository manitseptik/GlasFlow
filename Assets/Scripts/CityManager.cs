using System.Collections.Generic;
using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// GlasFlow'daki 10 tematik şehri (her biri 100 bölümlü, toplam 1.000 bölüm),
    /// yıldız kilit şartlarını ve şehre özel arka plan gradyan geçişlerini yönetir.
    /// </summary>
    public class CityManager : MonoBehaviour
    {
        public static CityManager Instance { get; private set; }

        [Header("Sahne Arka Plan Referansı")]
        [SerializeField] private Renderer backdropRenderer;

        private readonly List<CityDefinition> _cities = new List<CityDefinition>();
        private Texture2D _dynamicBackdropTex;
        private int _appliedBackdropCity = -1;

        public IReadOnlyList<CityDefinition> Cities => _cities;
        public int CityCount => _cities.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildCities();
        }

        private void OnDestroy()
        {
            if (_dynamicBackdropTex != null)
            {
                Destroy(_dynamicBackdropTex);
            }
        }

        /// <summary>
        /// 10 farklı tematik şehri, yüksek kontrastlı canlı renk paletleri ve yıldız şartlarıyla tanımlar.
        /// </summary>
        private void BuildCities()
        {
            _cities.Clear();

            // Ana yüksek kontrastlı üçlü (İstanbul vitrin paleti)
            Color electricBlue = Hex("#009DFF");
            Color vividMagenta = Hex("#FF1F8F");
            Color amberGold = Hex("#FFB800");

            // 1. İstanbul (Başlangıçta AÇIK — 0 yıldız)
            _cities.Add(new CityDefinition(
                0, "İstanbul", 0,
                Hex("#6B5BFA"), Hex("#9C7BFF"), Hex("#FFE2EC"), Hex("#FFFFFF"),
                Hex("#7D5CFF"),
                electricBlue, vividMagenta, amberGold
            ));

            // 2. Paris (80 yıldız)
            _cities.Add(new CityDefinition(
                1, "Paris", 80,
                Hex("#7A4598"), Hex("#D86AA6"), Hex("#FFE6DF"), Hex("#FFF5F0"),
                Hex("#FF3B8D"),
                Hex("#FF1F8F"), Hex("#009DFF"), Hex("#FFD166")
            ));

            // 3. Tokyo (180 yıldız)
            _cities.Add(new CityDefinition(
                2, "Tokyo", 180,
                Hex("#2B2F9C"), Hex("#B8329F"), Hex("#FF8EC7"), Hex("#E6F4FF"),
                Hex("#00B4FF"),
                Hex("#FF1F8F"), Hex("#00B8FF"), Hex("#FFE033")
            ));

            // 4. Venedik (300 yıldız)
            _cities.Add(new CityDefinition(
                3, "Venedik", 300,
                Hex("#0E6E9E"), Hex("#34C4C8"), Hex("#FFF0CE"), Hex("#FFFDF0"),
                Hex("#12B8C4"),
                Hex("#009DFF"), Hex("#FFB800"), Hex("#FF2F7D")
            ));

            // 5. New York (440 yıldız)
            _cities.Add(new CityDefinition(
                4, "New York", 440,
                Hex("#1F2B6C"), Hex("#4F4E9C"), Hex("#FFC98A"), Hex("#FFE8C2"),
                Hex("#FFB800"),
                Hex("#0088FF"), Hex("#FFB800"), Hex("#FF2B85")
            ));

            // 6. Kyoto (600 yıldız)
            _cities.Add(new CityDefinition(
                5, "Kyoto", 600,
                Hex("#6C4BB6"), Hex("#E07BAE"), Hex("#D6FAEA"), Hex("#FFF4F8"),
                Hex("#22C997"),
                Hex("#FF2985"), Hex("#00D29A"), Hex("#FFC400")
            ));

            // 7. Santorini (780 yıldız)
            _cities.Add(new CityDefinition(
                6, "Santorini", 780,
                Hex("#1565D8"), Hex("#4BA8FF"), Hex("#F0F8FF"), Hex("#FFFFFF"),
                Hex("#009DFF"),
                Hex("#007BFF"), Hex("#FF2688"), Hex("#FFBC00")
            ));

            // 8. Dubai (980 yıldız)
            _cities.Add(new CityDefinition(
                7, "Dubai", 980,
                Hex("#253D99"), Hex("#A87344"), Hex("#FFE4A8"), Hex("#FFF6DF"),
                Hex("#F5A600"),
                Hex("#FFB800"), Hex("#008CFF"), Hex("#FF1F7A")
            ));

            // 9. Reykjavik (1200 yıldız)
            _cities.Add(new CityDefinition(
                8, "Reykjavik", 1200,
                Hex("#393E9F"), Hex("#3DC7B6"), Hex("#E8E1FF"), Hex("#E6FFF9"),
                Hex("#2ED9C3"),
                Hex("#00E0B8"), Hex("#FF2A9D"), Hex("#5E7BFF")
            ));

            // 10. Rio (1450 yıldız)
            _cities.Add(new CityDefinition(
                9, "Rio", 1450,
                Hex("#0086D6"), Hex("#FF5C8A"), Hex("#FFE57F"), Hex("#FFF8DC"),
                Hex("#FF4A6E"),
                Hex("#FFB800"), Hex("#FF1F8F"), Hex("#00A2FF")
            ));
        }

        public CityDefinition GetCity(int cityIndex)
        {
            if (_cities.Count == 0) BuildCities();
            return _cities[Mathf.Clamp(cityIndex, 0, _cities.Count - 1)];
        }

        /// <summary>
        /// Toplam yıldıza göre şehrin açık olup olmadığını kontrol eder.
        /// </summary>
        public bool IsCityUnlocked(int cityIndex)
        {
            CityDefinition city = GetCity(cityIndex);
            int totalStars = SaveManager.Instance != null ? SaveManager.Instance.GetTotalStars() : 0;
            return totalStars >= city.requiredStars;
        }

        /// <summary>
        /// Seçilen şehrin renk paletine göre stüdyo arka plan gradyanını canlı olarak günceller.
        /// </summary>
        public void ApplyCityBackdrop(int cityIndex)
        {
            if (backdropRenderer == null || _appliedBackdropCity == cityIndex) return;
            _appliedBackdropCity = cityIndex;

            CityDefinition city = GetCity(cityIndex);
            const int w = 256;
            const int h = 512;

            if (_dynamicBackdropTex == null)
            {
                _dynamicBackdropTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                _dynamicBackdropTex.wrapMode = TextureWrapMode.Clamp;
                _dynamicBackdropTex.filterMode = FilterMode.Bilinear;
            }

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color grad = ny < 0.48f
                    ? Color.Lerp(city.backdropBottom, city.backdropMid, ny / 0.48f)
                    : Color.Lerp(city.backdropMid, city.backdropTop, (ny - 0.48f) / 0.52f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float dx = (nx - 0.5f) * 1.45f;
                    float dy = (ny - 0.46f) * 1.12f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Clamp01(1f - dist * 1.08f);
                    glow = glow * glow * 0.28f;

                    _dynamicBackdropTex.SetPixel(x, y, Color.Lerp(grad, city.backdropGlow, glow));
                }
            }
            _dynamicBackdropTex.Apply(false);

            Material mat = backdropRenderer.material;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _dynamicBackdropTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", _dynamicBackdropTex);
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }
    }
}
