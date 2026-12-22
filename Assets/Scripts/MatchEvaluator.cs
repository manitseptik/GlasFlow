using System.Collections.Generic;
using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// Oyuncunun kavanoza döktüğü reçine katmanlarını hedef şablonla kıyaslayıp
    /// %0 - %100 arası Match doğruluğu, yıldız sayısı ve altın ödülü hesaplar.
    /// </summary>
    public class MatchEvaluator : MonoBehaviour
    {
        [Header("Değerlendirme Ayarları")]
        [Tooltip("Hedef şablonu örneklemek için kullanılan dikey dilim sayısı")]
        [SerializeField, Range(40, 200)] private int sampleSlices = 100;

        /// <summary>
        /// Oyuncunun döktüğü katman listesini hedef seviye katmanlarıyla dilim bazlı karşılaştırır.
        /// Hem renk sırasını hem de her rengin yükseklik oranını adil biçimde puanlar.
        /// </summary>
        public MatchResult Evaluate(IReadOnlyList<ResinLayerData> pouredLayers, LevelDefinition level)
        {
            if (level == null || level.targetLayers == null || level.targetLayers.Length == 0)
            {
                return new MatchResult(0, 0, 0);
            }

            if (pouredLayers == null || pouredLayers.Count == 0)
            {
                return new MatchResult(0, 0, 0);
            }

            // Her iki yığını dikey eksende normalize edilmiş dizilere (0..sampleSlices-1) örnekler
            int[] targetGrid = BuildNormalizedGrid(level.targetLayers, sampleSlices);
            int[] playerGrid = BuildNormalizedGrid(pouredLayers, sampleSlices);

            int exactColorMatches = 0;
            for (int i = 0; i < sampleSlices; i++)
            {
                if (targetGrid[i] == playerGrid[i])
                {
                    exactColorMatches++;
                }
            }

            float sliceScore = (float)exactColorMatches / sampleSlices;

            // Ayrıca toplam renk oranı benzerliğini hesapla (%22 ağırlık)
            float[] targetDist = CalculateColorDistribution(targetGrid);
            float[] playerDist = CalculateColorDistribution(playerGrid);
            float distError = 0f;
            for (int c = 0; c < 3; c++)
            {
                distError += Mathf.Abs(targetDist[c] - playerDist[c]);
            }
            float distributionScore = Mathf.Clamp01(1f - (distError * 0.5f));

            // Ağırlıklı nihai eşleşme yüzdesi
            float rawMatch = (sliceScore * 0.78f) + (distributionScore * 0.22f);

            // Çok yüksek doğrulukta küçük bir cila toleransı (94+ -> 100'e yumuşak yaklaşım)
            if (rawMatch > 0.94f)
            {
                rawMatch = Mathf.Lerp(rawMatch, 1f, 0.35f);
            }

            int matchPercent = Mathf.Clamp(Mathf.RoundToInt(rawMatch * 100f), 0, 100);

            int stars = 0;
            if (matchPercent >= 90) stars = 3;
            else if (matchPercent >= 80) stars = 2;
            else if (matchPercent >= 70) stars = 1;

            int coins = (stars == 0)
                ? 0
                : Mathf.RoundToInt(25 + matchPercent * 0.75f + (stars == 3 ? 35 : 0));

            return new MatchResult(matchPercent, stars, coins);
        }

        private int[] BuildNormalizedGrid(IReadOnlyList<ResinLayerData> layers, int slices)
        {
            int[] grid = new int[slices];
            float total = 0f;
            for (int i = 0; i < layers.Count; i++)
            {
                total += Mathf.Max(0.001f, layers[i].fillRatio);
            }

            float cursor = 0f;
            for (int i = 0; i < layers.Count; i++)
            {
                float ratio = Mathf.Max(0.001f, layers[i].fillRatio) / total;
                int start = Mathf.Clamp(Mathf.RoundToInt(cursor * slices), 0, slices - 1);
                cursor += ratio;
                int end = (i == layers.Count - 1)
                    ? slices
                    : Mathf.Clamp(Mathf.RoundToInt(cursor * slices), start + 1, slices);

                for (int s = start; s < end; s++)
                {
                    grid[s] = layers[i].colorIndex;
                }
            }

            return grid;
        }

        private float[] CalculateColorDistribution(int[] grid)
        {
            float[] dist = new float[3];
            if (grid.Length == 0) return dist;

            for (int i = 0; i < grid.Length; i++)
            {
                int idx = Mathf.Clamp(grid[i], 0, 2);
                dist[idx] += 1f;
            }

            for (int c = 0; c < 3; c++)
            {
                dist[c] /= grid.Length;
            }

            return dist;
        }
    }
}
