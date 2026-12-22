using System.Collections;
using UnityEngine;

namespace GlasFlow
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Sistem Referansları")]
        [SerializeField] private PourController pourController;
        [SerializeField] private MatchEvaluator matchEvaluator;
        [SerializeField] private UIController uiController;
        [SerializeField] private CityManager cityManager;
        [SerializeField] private SaveManager saveManager;

        private int _currentCityIndex;
        private int _currentLevelNumber = 1;
        private LevelDefinition _activeLevel;
        private bool _isEvaluating;
        private GameScreenState _screenState = GameScreenState.MainMenu;

        public int CurrentCityIndex => _currentCityIndex;
        public int CurrentLevelNumber => _currentLevelNumber;
        public LevelDefinition ActiveLevel => _activeLevel;
        public GameScreenState ScreenState => _screenState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (pourController != null)
            {
                pourController.OnJarFull += HandleJarFull;
                pourController.OnFillProgressChanged += HandleFillProgress;
            }

            if (uiController != null)
            {
                uiController.OnPlayClicked += HandlePlayFromMenu;
                uiController.OnOpenCitiesClicked += ShowCitiesScreen;
                uiController.OnCitySelected += ShowLevelSelectScreen;
                uiController.OnLevelSelected += StartLevel;
                uiController.OnNextLevelClicked += LoadNextLevel;
                uiController.OnResetLevelClicked += RestartCurrentLevel;
                uiController.OnReturnToMenuClicked += ShowMainMenu;
            }

            if (saveManager != null)
            {
                _currentCityIndex = saveManager.LastCityIndex;
                _currentLevelNumber = saveManager.LastLevelNumber;
            }
            ShowMainMenu();
        }

        private void OnDestroy()
        {
            if (pourController != null)
            {
                pourController.OnJarFull -= HandleJarFull;
                pourController.OnFillProgressChanged -= HandleFillProgress;
            }

            if (uiController != null)
            {
                uiController.OnPlayClicked -= HandlePlayFromMenu;
                uiController.OnOpenCitiesClicked -= ShowCitiesScreen;
                uiController.OnCitySelected -= ShowLevelSelectScreen;
                uiController.OnLevelSelected -= StartLevel;
                uiController.OnNextLevelClicked -= LoadNextLevel;
                uiController.OnResetLevelClicked -= RestartCurrentLevel;
                uiController.OnReturnToMenuClicked -= ShowMainMenu;
            }
        }

        public void ShowMainMenu()
        {
            _isEvaluating = false;
            _screenState = GameScreenState.MainMenu;

            if (cityManager != null)
            {
                cityManager.ApplyCityBackdrop(_currentCityIndex);
                CityDefinition city = cityManager.GetCity(_currentCityIndex);
                if (pourController != null)
                {
                    pourController.SetupShowcase(city.primaryPalette);
                }
            }

            if (uiController != null)
            {
                uiController.SetScreenState(GameScreenState.MainMenu);
            }
        }

        public void ShowCitiesScreen()
        {
            _isEvaluating = false;
            _screenState = GameScreenState.Cities;

            if (pourController != null) pourController.SetCanPour(false);

            if (uiController != null)
            {
                uiController.PopulateCitiesList();
                uiController.SetScreenState(GameScreenState.Cities);
            }
        }

        public void ShowLevelSelectScreen(int cityIndex)
        {
            if (cityManager != null && !cityManager.IsCityUnlocked(cityIndex))
            {
                return;
            }

            _currentCityIndex = cityIndex;
            _screenState = GameScreenState.LevelSelect;

            if (cityManager != null)
            {
                cityManager.ApplyCityBackdrop(cityIndex);
                CityDefinition city = cityManager.GetCity(cityIndex);
                if (pourController != null)
                {
                    pourController.SetupShowcase(city.primaryPalette);
                }
                if (uiController != null)
                {
                    uiController.PopulateLevelGrid(city);
                }
            }

            if (uiController != null)
            {
                uiController.SetScreenState(GameScreenState.LevelSelect);
            }
        }

        private void HandlePlayFromMenu()
        {
            int cityIdx = saveManager != null ? saveManager.LastCityIndex : 0;
            int lvlNum = saveManager != null ? saveManager.LastLevelNumber : 1;

            if (cityManager != null && !cityManager.IsCityUnlocked(cityIdx))
            {
                cityIdx = 0;
                lvlNum = 1;
            }

            StartLevel(cityIdx, lvlNum);
        }

        public void StartLevel(int cityIndex, int levelNumber)
        {
            _isEvaluating = false;
            _currentCityIndex = Mathf.Clamp(cityIndex, 0, SaveManager.CityCount - 1);
            _currentLevelNumber = Mathf.Clamp(levelNumber, 1, SaveManager.LevelsPerCity);
            _screenState = GameScreenState.Playing;

            CityDefinition city = cityManager != null ? cityManager.GetCity(_currentCityIndex) : null;
            if (cityManager != null)
            {
                cityManager.ApplyCityBackdrop(_currentCityIndex);
            }

            _activeLevel = LevelDataGenerator.GenerateLevel(city, _currentLevelNumber);

            if (saveManager != null)
            {
                saveManager.SetLastPlayed(_currentCityIndex, _currentLevelNumber);
            }

            if (pourController != null)
            {
                pourController.SetupLevel(_activeLevel.palette);
            }

            int totalCoins = saveManager != null ? saveManager.TotalCoins : 0;
            if (uiController != null)
            {
                uiController.SetupLevelUI(_activeLevel, totalCoins);
                uiController.SetScreenState(GameScreenState.Playing);
            }
        }

        public void LoadNextLevel()
        {
            if (_currentLevelNumber < SaveManager.LevelsPerCity)
            {
                StartLevel(_currentCityIndex, _currentLevelNumber + 1);
            }
            else if (_currentCityIndex + 1 < SaveManager.CityCount && cityManager != null && cityManager.IsCityUnlocked(_currentCityIndex + 1))
            {
                StartLevel(_currentCityIndex + 1, 1);
            }
            else
            {
                ShowCitiesScreen();
            }
        }

        public void RestartCurrentLevel()
        {
            StartLevel(_currentCityIndex, _currentLevelNumber);
        }

        private void HandleFillProgress(float progress)
        {
            if (uiController != null)
            {
                uiController.UpdateFillIndicator(progress);
            }
        }

        private void HandleJarFull()
        {
            if (_isEvaluating || _screenState != GameScreenState.Playing) return;
            _isEvaluating = true;
            StartCoroutine(EvaluateAndCelebrateRoutine());
        }

        private IEnumerator EvaluateAndCelebrateRoutine()
        {
            if (pourController != null) pourController.SetCanPour(false);
            yield return new WaitForSeconds(0.42f);

            MatchResult rawResult = (matchEvaluator != null && pourController != null)
                ? matchEvaluator.Evaluate(pourController.PouredLayers, _activeLevel)
                : new MatchResult(0, 0, 0);

            bool isNewBest = false;
            if (saveManager != null && rawResult.stars > 0)
            {
                isNewBest = saveManager.RecordLevelResult(_currentCityIndex, _currentLevelNumber, rawResult.stars, rawResult.coinsEarned);
            }

            MatchResult finalResult = new MatchResult(rawResult.matchPercent, rawResult.stars, rawResult.coinsEarned, isNewBest);
            int updatedCoins = saveManager != null ? saveManager.TotalCoins : rawResult.coinsEarned;

            _screenState = GameScreenState.Completed;

            if (rawResult.stars > 0)
            {
                if (pourController != null) pourController.PlayCelebrationSequence();
                if (SoundManager.Instance != null) SoundManager.Instance.PlayCelebration();
            }

            yield return new WaitForSeconds(0.50f);

            if (uiController != null)
            {
                uiController.SetScreenState(GameScreenState.Completed);
                uiController.ShowCompletionPanel(finalResult, updatedCoins);
            }
        }
    }
}

