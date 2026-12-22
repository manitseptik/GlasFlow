using System;
using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// Oyuncunun kavanoza döktüğü tek bir reçine katmanını temsil eder.
    /// </summary>
    [Serializable]
    public struct ResinLayerData
    {
        // 0, 1 veya 2 — döküm makinesindeki 3 renkten hangisi olduğu
        public int colorIndex;

        // Kavanoz yüksekliğine göre normalize edilmiş katman kalınlığı (0..1 arası)
        [Range(0.05f, 1f)]
        public float fillRatio;

        public ResinLayerData(int colorIndex, float fillRatio)
        {
            this.colorIndex = Mathf.Clamp(colorIndex, 0, 2);
            this.fillRatio = Mathf.Clamp01(fillRatio);
        }
    }

    /// <summary>
    /// Bir seviyenin 3 renk paletini, şehir bilgisini ve hedef katman dizilimini tanımlar.
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        // Şehir indeksi (0..9)
        public int cityIndex;

        // Şehir içindeki bölüm numarası (1..100)
        public int levelNumber = 1;

        // Seviyenin görünen kısa adı
        public string levelName = "İstanbul #1";

        // 3 nozzle ucuna karşılık gelen yüksek kontrastlı canlı reçine renkleri
        public Color[] palette = new Color[3];

        // Alttan üste doğru hedeflenen renk katmanları ve oranları
        public ResinLayerData[] targetLayers = Array.Empty<ResinLayerData>();

        public LevelDefinition(int cityIndex, int levelNumber, string levelName, Color c0, Color c1, Color c2, ResinLayerData[] targetLayers)
        {
            this.cityIndex = cityIndex;
            this.levelNumber = levelNumber;
            this.levelName = levelName;
            this.palette = new Color[] { c0, c1, c2 };
            this.targetLayers = targetLayers;
        }
    }

    /// <summary>
    /// MatchEvaluator tarafından döndürülen seviye değerlendirme sonucudur.
    /// </summary>
    [Serializable]
    public struct MatchResult
    {
        public int matchPercent;
        public int stars;
        public int coinsEarned;
        public bool isNewBestStars;

        public MatchResult(int matchPercent, int stars, int coinsEarned, bool isNewBestStars = false)
        {
            this.matchPercent = Mathf.Clamp(matchPercent, 0, 100);
            this.stars = Mathf.Clamp(stars, 0, 3);
            this.coinsEarned = Mathf.Max(0, coinsEarned);
            this.isNewBestStars = isNewBestStars;
        }
    }

    /// <summary>
    /// 10 tematik şehirden birinin kimliğini, kilit şartını ve arka plan gradyan paletini taşır.
    /// </summary>
    [Serializable]
    public class CityDefinition
    {
        public int cityIndex;
        public string cityName;
        public int requiredStars;

        // Şehir temalı arka plan stüdyo gradyanı renkleri
        public Color backdropTop;
        public Color backdropMid;
        public Color backdropBottom;
        public Color backdropGlow;

        // Şehir kartında görünen ve seviye üretimini besleyen vurgu renkleri
        public Color accentColor;
        public Color[] primaryPalette = new Color[3];

        public CityDefinition(
            int cityIndex, string cityName, int requiredStars,
            Color top, Color mid, Color bottom, Color glow,
            Color accent, Color c0, Color c1, Color c2)
        {
            this.cityIndex = cityIndex;
            this.cityName = cityName;
            this.requiredStars = requiredStars;
            this.backdropTop = top;
            this.backdropMid = mid;
            this.backdropBottom = bottom;
            this.backdropGlow = glow;
            this.accentColor = accent;
            this.primaryPalette = new Color[] { c0, c1, c2 };
        }
    }

    /// <summary>
    /// Tek bir şehre ait 100 bölümün yıldız ilerlemesini saklayan serileştirilebilir sınıf.
    /// </summary>
    [Serializable]
    public class CitySaveData
    {
        // Her bölüm için en fazla 3 yıldız (100 elemanlı dizi)
        public int[] levelStars = new int[100];

        // Şehir içinde oyuncunun açtığı en yüksek bölüm numarası (1..100)
        public int highestUnlockedLevel = 1;
    }

    /// <summary>
    /// PlayerPrefs JSON kaydı için tüm oyun ilerleme ve ayar verilerini tutar.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int totalCoins = 0;
        public bool soundEnabled = true;
        public bool hapticsEnabled = true;
        public int lastCityIndex = 0;
        public int lastLevelNumber = 1;
        public CitySaveData[] cities = new CitySaveData[10];

        public void EnsureInitialized(int cityCount, int levelsPerCity)
        {
            if (cities == null || cities.Length != cityCount)
            {
                CitySaveData[] newCities = new CitySaveData[cityCount];
                for (int i = 0; i < cityCount; i++)
                {
                    if (cities != null && i < cities.Length && cities[i] != null)
                    {
                        newCities[i] = cities[i];
                    }
                    else
                    {
                        newCities[i] = new CitySaveData();
                    }
                }
                cities = newCities;
            }

            for (int i = 0; i < cities.Length; i++)
            {
                if (cities[i] == null) cities[i] = new CitySaveData();
                if (cities[i].levelStars == null || cities[i].levelStars.Length != levelsPerCity)
                {
                    int[] arr = new int[levelsPerCity];
                    if (cities[i].levelStars != null)
                    {
                        int copyLen = Mathf.Min(arr.Length, cities[i].levelStars.Length);
                        Array.Copy(cities[i].levelStars, arr, copyLen);
                    }
                    cities[i].levelStars = arr;
                }
                cities[i].highestUnlockedLevel = Mathf.Clamp(cities[i].highestUnlockedLevel, 1, levelsPerCity);
            }
        }
    }

    /// <summary>
    /// Oyunun aktif ekran durumunu temsil eder.
    /// </summary>
    public enum GameScreenState
    {
        MainMenu,
        Cities,
        LevelSelect,
        Playing,
        Completed
    }
}
