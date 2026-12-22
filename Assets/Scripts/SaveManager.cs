using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// 10 şehir x 100 bölüm ilerlemesini, kazanılan yıldızları, altını ve
    /// ses/titreşim ayarlarını PlayerPrefs içinde JSON olarak kalıcı biçimde saklar.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private const string SaveKey = "GlasFlow_SaveData_V2";
        public const int CityCount = 10;
        public const int LevelsPerCity = 100;

        private SaveData _data;

        public int TotalCoins => _data != null ? _data.totalCoins : 0;
        public bool SoundEnabled => _data == null || _data.soundEnabled;
        public bool HapticsEnabled => _data == null || _data.hapticsEnabled;
        public int LastCityIndex => _data != null ? Mathf.Clamp(_data.lastCityIndex, 0, CityCount - 1) : 0;
        public int LastLevelNumber => _data != null ? Mathf.Clamp(_data.lastLevelNumber, 1, LevelsPerCity) : 1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Load();
        }

        /// <summary>
        /// Kayıtlı JSON verisini yükler; kayıt yoksa yeni başlangıç verisi oluşturur.
        /// </summary>
        public void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                string json = PlayerPrefs.GetString(SaveKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    _data = JsonUtility.FromJson<SaveData>(json);
                }
            }

            if (_data == null)
            {
                _data = new SaveData();
            }

            _data.EnsureInitialized(CityCount, LevelsPerCity);
        }

        /// <summary>
        /// Mevcut veriyi JSON formatında diske (PlayerPrefs) yazar.
        /// </summary>
        public void Save()
        {
            if (_data == null) return;
            _data.EnsureInitialized(CityCount, LevelsPerCity);
            string json = JsonUtility.ToJson(_data);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Belirtilen şehir ve bölüm için kazanılan yıldızı (en yüksek değeri koruyarak) kaydeder.
        /// </summary>
        public bool RecordLevelResult(int cityIndex, int levelNumber, int starsEarned, int coinsEarned)
        {
            EnsureData();
            cityIndex = Mathf.Clamp(cityIndex, 0, CityCount - 1);
            int idx = Mathf.Clamp(levelNumber - 1, 0, LevelsPerCity - 1);

            CitySaveData cityData = _data.cities[cityIndex];
            int prevBest = cityData.levelStars[idx];
            bool isNewBest = starsEarned > prevBest;

            if (isNewBest)
            {
                cityData.levelStars[idx] = Mathf.Clamp(starsEarned, 1, 3);
            }

            // Bir sonraki bölümü aç
            if (levelNumber < LevelsPerCity && cityData.highestUnlockedLevel <= levelNumber)
            {
                cityData.highestUnlockedLevel = levelNumber + 1;
            }

            _data.totalCoins += Mathf.Max(0, coinsEarned);
            _data.lastCityIndex = cityIndex;
            _data.lastLevelNumber = Mathf.Min(LevelsPerCity, levelNumber + 1);
            Save();
            return isNewBest;
        }

        public int GetLevelStars(int cityIndex, int levelNumber)
        {
            EnsureData();
            cityIndex = Mathf.Clamp(cityIndex, 0, CityCount - 1);
            int idx = Mathf.Clamp(levelNumber - 1, 0, LevelsPerCity - 1);
            return _data.cities[cityIndex].levelStars[idx];
        }

        public int GetHighestUnlockedLevel(int cityIndex)
        {
            EnsureData();
            cityIndex = Mathf.Clamp(cityIndex, 0, CityCount - 1);
            return _data.cities[cityIndex].highestUnlockedLevel;
        }

        public int GetCityStars(int cityIndex)
        {
            EnsureData();
            cityIndex = Mathf.Clamp(cityIndex, 0, CityCount - 1);
            int sum = 0;
            int[] arr = _data.cities[cityIndex].levelStars;
            for (int i = 0; i < arr.Length; i++)
            {
                sum += arr[i];
            }
            return sum;
        }

        public int GetTotalStars()
        {
            EnsureData();
            int total = 0;
            for (int c = 0; c < _data.cities.Length; c++)
            {
                total += GetCityStars(c);
            }
            return total;
        }

        public void SetLastPlayed(int cityIndex, int levelNumber)
        {
            EnsureData();
            _data.lastCityIndex = Mathf.Clamp(cityIndex, 0, CityCount - 1);
            _data.lastLevelNumber = Mathf.Clamp(levelNumber, 1, LevelsPerCity);
            Save();
        }

        public void SetSoundEnabled(bool enabled)
        {
            EnsureData();
            _data.soundEnabled = enabled;
            Save();
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetMuted(!enabled);
            }
        }

        public void SetHapticsEnabled(bool enabled)
        {
            EnsureData();
            _data.hapticsEnabled = enabled;
            Save();
        }

        private void EnsureData()
        {
            if (_data == null) Load();
        }
    }
}
