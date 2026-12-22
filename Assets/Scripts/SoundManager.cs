using UnityEngine;

namespace GlasFlow
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Ses Kanalları")]
        [SerializeField] private AudioSource pourSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Genel Ses Seviyeleri")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float pourMaxVolume = 0.36f;

        // Sabit aralık, mevcut sahnelerde kayıtlı eski geniş pitch aralığının yerini alır.
        private const float EmptyPourPitch = 0.98f;
        private const float FullPourPitch = 1.08f;
        private const float PourAttack = 0.12f;
        private const float PourRelease = 0.21f;
        private const float SfxGain = 0.42f;
        private const string AudioFolder = "GlasFlowAudio/";

        private readonly AudioSource[] _sfxVoices = new AudioSource[4];
        private readonly AudioClip[] _starClips = new AudioClip[3];
        private AudioClip _buttonDownClip;
        private AudioClip _buttonUpClip;
        private AudioClip _celebrationClip;

        private bool _isPouring;
        private bool _isMuted;
        private float _pourEnvelope;
        private float _sfxEnvelope = 1f;
        private float _targetPourPitch = EmptyPourPitch;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (pourSource == null) pourSource = gameObject.AddComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

            ConfigureSource(pourSource, true);
            _sfxVoices[0] = sfxSource;
            for (int i = 0; i < _sfxVoices.Length; i++)
            {
                if (i > 0)
                {
                    _sfxVoices[i] = gameObject.AddComponent<AudioSource>();
                    _sfxVoices[i].outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
                }
                ConfigureSource(_sfxVoices[i], false);
            }

            // ResinPour: earthcalling, "Pouring water in mug in sink" (public domain).
            // Drop and glass samples: Kenney, Interface Sounds (CC0).
            pourSource.clip = LoadClip("ResinPour");
            _buttonDownClip = LoadClip("DropDown");
            _buttonUpClip = LoadClip("DropUp");
            for (int i = 0; i < _starClips.Length; i++) _starClips[i] = LoadClip("Star" + (i + 1));
            _celebrationClip = LoadClip("Celebration");
        }

        private static AudioClip LoadClip(string name) => Resources.Load<AudioClip>(AudioFolder + name);

        private static void ConfigureSource(AudioSource source, bool loop)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.pitch = 1f;
            source.volume = 0f;
        }

        private void Start()
        {
            if (SaveManager.Instance != null)
            {
                _isMuted = !SaveManager.Instance.SoundEnabled;
            }
            _sfxEnvelope = _isMuted ? 0f : 1f;
        }

        private void Update()
        {
            // Kare takılmalarında tek adımda tam seviyeye sıçramayı engeller.
            float delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _sfxEnvelope = Mathf.MoveTowards(_sfxEnvelope, _isMuted ? 0f : 1f, delta / 0.05f);
            foreach (AudioSource voice in _sfxVoices)
            {
                voice.volume = masterVolume * SfxGain * Shape(_sfxEnvelope);
                if (_isMuted && _sfxEnvelope == 0f && voice.isPlaying) voice.Stop();
            }

            bool playPour = _isPouring && !_isMuted && pourSource.clip != null;
            if (playPour && !pourSource.isPlaying)
            {
                pourSource.volume = 0f;
                pourSource.pitch = _targetPourPitch;
                pourSource.Play();
                return;
            }

            _pourEnvelope = Mathf.MoveTowards(_pourEnvelope, playPour ? 1f : 0f,
                delta / (playPour ? PourAttack : PourRelease));
            pourSource.volume = masterVolume * pourMaxVolume * Shape(_pourEnvelope);
            pourSource.pitch = Mathf.Lerp(pourSource.pitch, _targetPourPitch, 1f - Mathf.Exp(-delta / 0.14f));
            if (!playPour && _pourEnvelope == 0f && pourSource.isPlaying) pourSource.Stop();
        }

        public void SetPouring(bool isPouring, float fillNormalized)
        {
            _isPouring = isPouring;
            if (isPouring)
            {
                _targetPourPitch = Mathf.Lerp(EmptyPourPitch, FullPourPitch, Mathf.Clamp01(fillNormalized));
            }
        }

        public void PlayButtonDown(int colorIndex)
        {
            PlaySfx(_buttonDownClip, 0.96f + 0.04f * Mathf.Clamp(colorIndex, 0, 2));
        }

        public void PlayButtonUp() => PlaySfx(_buttonUpClip);

        public void PlayMenuClick() => PlaySfx(_buttonDownClip, 1.12f);

        public void PlayStarChime(int starIndex)
        {
            if (starIndex >= 0 && starIndex < _starClips.Length) PlaySfx(_starClips[starIndex]);
        }

        public void PlayCelebration()
        {
            SetPouring(false, 1f);
            PlaySfx(_celebrationClip);
        }

        public void SetMuted(bool muted) => _isMuted = muted;

        private void PlaySfx(AudioClip clip, float pitch = 1f)
        {
            if (_isMuted || !isActiveAndEnabled || clip == null) return;
            foreach (AudioSource voice in _sfxVoices)
            {
                // Eşzamanlı ses sayısı sınırlı olduğundan miksin tepe seviyesi de sınırlı.
                if (voice.isPlaying) continue;
                voice.volume = masterVolume * SfxGain * Shape(_sfxEnvelope);
                voice.pitch = pitch;
                voice.clip = clip;
                voice.Play();
                return;
            }
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            _isPouring = false;
            _pourEnvelope = 0f;
            pourSource.Stop();
            foreach (AudioSource voice in _sfxVoices) voice.Stop();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static float Shape(float t) => t * t * (3f - 2f * t);
    }
}
