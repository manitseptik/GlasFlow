using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// 10 şehrin her biri için 100'er adet (toplam 1.000) deterministik,
    /// zorluğu kademeli artan ve yüksek kontrastlı 3 renkli bölüm verisi üretir.
    /// </summary>
    public static class LevelDataGenerator
    {
        /// <summary>
        /// Belirtilen şehir ve bölüm numarası (1..100) için her zaman aynı sonucu üreten LevelDefinition döndürür.
        /// </summary>
        public static LevelDefinition GenerateLevel(CityDefinition city, int levelNumber)
        {
            levelNumber = Mathf.Clamp(levelNumber, 1, SaveManager.LevelsPerCity);
            int cityIdx = city != null ? city.cityIndex : 0;
            string cityName = city != null ? city.cityName : "İstanbul";

            // Her bölüm için sabit ama benzersiz seed
            int seed = (cityIdx + 1) * 100003 + levelNumber * 7919;
            Random.State prev = Random.state;
            Random.InitState(seed);

            // Ana 3 renk paletini şehrin yüksek kontrastlı paletinden al; bazı bölümlerde sırayı değiştir
            Color[] basePal = (city != null && city.primaryPalette != null && city.primaryPalette.Length >= 3)
                ? city.primaryPalette
                : new[]
                {
                    new Color(0.00f, 0.62f, 1.00f), // Elektrik Mavisi (#009DFF)
                    new Color(1.00f, 0.12f, 0.56f), // Canlı Fuşya/Magenta (#FF1F8F)
                    new Color(1.00f, 0.72f, 0.00f)  // Parlak Altın/Kehribar (#FFB800)
                };

            // Küçük ama temiz doygunluk koruyucu ton varyasyonu (beyaz/soluk görünmez)
            Color[] palette = new Color[3];
            int shift = (levelNumber - 1) % 3;
            for (int i = 0; i < 3; i++)
            {
                Color c = basePal[(i + shift) % 3];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                float hueOffset = (levelNumber == 1 && cityIdx == 0) ? 0f : Random.Range(-0.025f, 0.025f);
                palette[i] = Color.HSVToRGB(
                    Mathf.Repeat(h + hueOffset, 1f),
                    Mathf.Clamp(s, 0.85f, 1.0f),
                    Mathf.Clamp(v, 0.90f, 1.0f)
                );
            }

            // İstanbul 1. bölüm: vitrinlik temiz 3 eşit katman (Elektrik Mavisi - Fuşya - Altın)
            ResinLayerData[] layers;
            if (cityIdx == 0 && levelNumber == 1)
            {
                layers = new[]
                {
                    new ResinLayerData(0, 0.34f),
                    new ResinLayerData(1, 0.33f),
                    new ResinLayerData(2, 0.33f)
                };
            }
            else
            {
                // Seviye ilerledikçe katman sayısı 3 -> 7 arasında kademeli artar
                int layerCount = 3;
                if (levelNumber > 80) layerCount = Random.Range(5, 8);
                else if (levelNumber > 50) layerCount = Random.Range(4, 7);
                else if (levelNumber > 20) layerCount = Random.Range(4, 6);
                else if (levelNumber > 6) layerCount = Random.Range(3, 5);

                layers = new ResinLayerData[layerCount];
                int lastColor = -1;
                float total = 0f;

                for (int i = 0; i < layerCount; i++)
                {
                    int colorIdx = Random.Range(0, 3);
                    if (colorIdx == lastColor)
                    {
                        colorIdx = (colorIdx + Random.Range(1, 3)) % 3;
                    }
                    lastColor = colorIdx;

                    // İlk bölümlerde daha cömert ve dengeli oranlar, ileride daha hassas şeritler
                    float minW = levelNumber > 45 ? 0.14f : 0.22f;
                    float maxW = levelNumber > 45 ? 0.40f : 0.38f;
                    float weight = Random.Range(minW, maxW);
                    layers[i] = new ResinLayerData(colorIdx, weight);
                    total += weight;
                }

                for (int i = 0; i < layerCount; i++)
                {
                    layers[i].fillRatio /= total;
                }
            }

            Random.state = prev;
            return new LevelDefinition(cityIdx, levelNumber, $"{cityName} #{levelNumber}", palette[0], palette[1], palette[2], layers);
        }
    }
}
