using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GlasFlow
{
    /// <summary>
    /// 3 uçlu döküm makinesinin yaylanan piston/nozzle animasyonlarını,
    /// yüksek kontrastlı parlak sıvı ipini (stream), kavanoz içindeki spiral/burgu reçine birikimini,
    /// altın parıltı efektlerini, mikro kamera sarsıntısını ve squash-stretch hareketlerini yönetir.
    /// </summary>
    public class PourController : MonoBehaviour
    {
        [Serializable]
        public class NozzleRig
        {
            [Tooltip("Aşağı-yukarı yaylanan piston/nozzle kökü")]
            public Transform nozzlePivot;

            [Tooltip("Sıvının çıktığı uç nokta")]
            public Transform tipPoint;

            [Tooltip("Nozzle üzerindeki renk gösterge bileziği")]
            public Renderer colorIndicatorRenderer;

            [Tooltip("Akış sırasında uzanan parlak sıvı ipi (silindir/stream)")]
            public Transform streamTransform;

            [Tooltip("Sıvı ipinin Renderer bileşeni")]
            public Renderer streamRenderer;

            [Tooltip("Nozzle ucundaki hafif buhar/parıltı partikülleri")]
            public ParticleSystem tipMistParticles;

            [HideInInspector] public Vector3 restLocalPos;
            [HideInInspector] public float springVelocity;
            [HideInInspector] public float currentDrop;
        }

        [Header("Döküm Mekanizması")]
        [SerializeField] private NozzleRig[] nozzles = new NozzleRig[3];
        [SerializeField] private float nozzleDropDistance = 0.42f;
        [SerializeField] private float springStiffness = 220f;
        [SerializeField] private float springDamping = 18f;

        [Header("Kavanoz & Döner Stand")]
        [SerializeField] private Transform turntablePivot;
        [SerializeField] private Transform jarSquashRoot;
        [SerializeField] private Transform fillContainer;
        [SerializeField] private Transform fillBottomPoint;

        [Header("Kamera Sarsıntısı (Juice)")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float shakeDecay = 3.8f;

        [Header("Dolum Parametreleri")]
        [SerializeField] private float jarInnerHeight = 1.65f;
        [SerializeField] private float spiralRadius = 0.29f;
        [SerializeField] private float pourSpeed = 0.24f;
        [SerializeField] private float spiralBeadInterval = 0.016f;
        [SerializeField] private float spiralAngularSpeed = 13.5f;
        [SerializeField] private float baseTurntableSpeed = 16f;
        [SerializeField] private float pourTurntableSpeed = 72f;
        [SerializeField] private float celebrationSpinSpeed = 140f;

        [Header("Materyal & Efektler")]
        [SerializeField] private Material baseResinMaterial;
        [SerializeField] private ParticleSystem impactSparkleParticles;
        [SerializeField] private ParticleSystem goldenStarBurstParticles;
        [SerializeField] private ParticleSystem celebrationConfettiParticles;
        [SerializeField] private bool enableHaptics = true;

        public Action<float> OnFillProgressChanged;
        public Action OnJarFull;

        private int _activeNozzleIndex = -1;
        private bool _canPour;
        private bool _isCelebrating;
        private float _currentFill;
        private float _spiralAngle;
        private float _beadTimer;
        private float _hapticTimer;
        private float _squashAmount;
        private float _squashVelocity;
        private Vector3 _jarRestScale = Vector3.one;

        // Mikro ekran sarsıntısı
        private Vector3 _cameraRestLocalPos;
        private bool _hasCameraRest;
        private float _shakeIntensity;

        private readonly Color[] _activePalette = new Color[3];
        private readonly Material[] _resinMaterials = new Material[3];
        private readonly List<ResinLayerData> _pouredLayers = new List<ResinLayerData>();
        private readonly List<GameObject> _spawnedBeads = new List<GameObject>();
        private Mesh _beadMesh;
        private MaterialPropertyBlock _mpb;

        public bool IsPouring => _activeNozzleIndex >= 0;
        public float CurrentFill => _currentFill;
        public IReadOnlyList<ResinLayerData> PouredLayers => _pouredLayers;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();

            if (jarSquashRoot != null)
            {
                _jarRestScale = jarSquashRoot.localScale;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            if (cameraTransform != null)
            {
                _cameraRestLocalPos = cameraTransform.localPosition;
                _hasCameraRest = true;
            }

            if (nozzles != null)
            {
                for (int i = 0; i < nozzles.Length; i++)
                {
                    if (nozzles[i] != null && nozzles[i].nozzlePivot != null)
                    {
                        nozzles[i].restLocalPos = nozzles[i].nozzlePivot.localPosition;
                    }
                    if (nozzles[i] != null && nozzles[i].streamTransform != null)
                    {
                        nozzles[i].streamTransform.gameObject.SetActive(false);
                    }
                }
            }

            GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _beadMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempSphere);
        }

        private void Update()
        {
            HandleKeyboardShortcuts();
            UpdateNozzleSprings(Time.deltaTime);
            UpdateTurntableAndSquash(Time.deltaTime);
            UpdateCameraShake(Time.deltaTime);

            if (_canPour && _activeNozzleIndex >= 0 && !_isCelebrating)
            {
                UpdateActivePour(Time.deltaTime);
            }
            else
            {
                HideAllStreams();
            }
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !_canPour || _isCelebrating) return;

            if (kb.digit1Key.wasPressedThisFrame) StartPour(0);
            if (kb.digit1Key.wasReleasedThisFrame) StopPour(0);

            if (kb.digit2Key.wasPressedThisFrame) StartPour(1);
            if (kb.digit2Key.wasReleasedThisFrame) StopPour(1);

            if (kb.digit3Key.wasPressedThisFrame) StartPour(2);
            if (kb.digit3Key.wasReleasedThisFrame) StopPour(2);
        }

        /// <summary>
        /// Ana menü vitrini için kavanoza örnek parlak 3 katman doldurur ve dökümü kilitli tutar.
        /// </summary>
        public void SetupShowcase(Color[] palette)
        {
            ClearJar();
            _isCelebrating = false;
            _canPour = false;
            _activeNozzleIndex = -1;
            _currentFill = 0f;

            if (palette != null && palette.Length >= 3)
            {
                for (int i = 0; i < 3; i++)
                {
                    _activePalette[i] = palette[i];
                    ApplyNozzleColor(i, palette[i]);
                }

                // Ana menüde arka planda ışıldayan dekoratif reçine katmanları oluştur
                float angle = 0f;
                const int totalSteps = 54;
                for (int s = 0; s < totalSteps; s++)
                {
                    float f = (float)s / (totalSteps - 1);
                    int cIdx = s < 18 ? 0 : (s < 36 ? 1 : 2);
                    angle += 0.34f;
                    SpawnSpiralBead(cIdx, f * 0.88f, angle);
                }
            }
        }

        /// <summary>
        /// Yeni bölüm için yüksek kontrastlı paleti uygular, kavanozu ve spiral katmanları sıfırlar.
        /// </summary>
        public void SetupLevel(Color[] palette)
        {
            ClearJar();
            _isCelebrating = false;
            _canPour = true;
            _activeNozzleIndex = -1;
            _currentFill = 0f;
            _spiralAngle = 0f;
            _beadTimer = 0f;
            _squashAmount = 0f;
            _squashVelocity = 0f;

            if (jarSquashRoot != null)
            {
                jarSquashRoot.localScale = _jarRestScale;
            }

            if (palette != null && palette.Length >= 3)
            {
                for (int i = 0; i < 3; i++)
                {
                    _activePalette[i] = palette[i];
                    ApplyNozzleColor(i, palette[i]);
                }
            }

            OnFillProgressChanged?.Invoke(0f);
        }

        public void ClearJar()
        {
            _pouredLayers.Clear();
            for (int i = _spawnedBeads.Count - 1; i >= 0; i--)
            {
                if (_spawnedBeads[i] != null)
                {
                    Destroy(_spawnedBeads[i]);
                }
            }
            _spawnedBeads.Clear();
            HideAllStreams();

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetPouring(false, 0f);
            }
        }

        public void StartPour(int colorIndex)
        {
            if (!_canPour || _isCelebrating) return;
            if (colorIndex < 0 || colorIndex >= nozzles.Length) return;
            if (_currentFill >= 1f) return;

            bool changedColor = _activeNozzleIndex != colorIndex;
            _activeNozzleIndex = colorIndex;

            if (changedColor)
            {
                _squashVelocity -= 1.85f;
                AddCameraShake(0.028f);

                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayButtonDown(colorIndex);
                }

                NozzleRig rig = nozzles[colorIndex];
                if (rig != null && rig.tipMistParticles != null)
                {
                    var main = rig.tipMistParticles.main;
                    main.startColor = Color.Lerp(_activePalette[colorIndex], Color.white, 0.35f);
                    rig.tipMistParticles.Play();
                }

                TriggerSoftHaptic();
            }
        }

        public void StopPour(int colorIndex)
        {
            if (_activeNozzleIndex != colorIndex) return;

            NozzleRig rig = nozzles[colorIndex];
            if (rig != null && rig.tipMistParticles != null)
            {
                rig.tipMistParticles.Stop();
            }

            _activeNozzleIndex = -1;
            HideAllStreams();

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetPouring(false, _currentFill);
                SoundManager.Instance.PlayButtonUp();
            }
        }

        public void SetCanPour(bool canPour)
        {
            _canPour = canPour;
            if (!canPour && _activeNozzleIndex >= 0)
            {
                StopPour(_activeNozzleIndex);
            }
        }

        /// <summary>
        /// Bölüm tamamlandığında mikro kamera sarsıntısı, titreşim,
        /// altın sarısı (#FFE57F) parıltı/yıldız partikülleri ve konfeti patlamasını başlatır.
        /// </summary>
        public void PlayCelebrationSequence()
        {
            _isCelebrating = true;
            SetCanPour(false);
            _squashVelocity += 3.8f;
            AddCameraShake(0.11f);
            TriggerSoftHaptic();

            if (goldenStarBurstParticles != null)
            {
                goldenStarBurstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                goldenStarBurstParticles.Play();
            }

            if (celebrationConfettiParticles != null)
            {
                celebrationConfettiParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                celebrationConfettiParticles.Play();
            }

            if (impactSparkleParticles != null)
            {
                impactSparkleParticles.Emit(32);
            }
        }

        public void AddCameraShake(float amount)
        {
            _shakeIntensity = Mathf.Clamp(_shakeIntensity + amount, 0f, 0.22f);
        }

        private void UpdateCameraShake(float dt)
        {
            if (!_hasCameraRest || cameraTransform == null) return;

            if (_shakeIntensity > 0.001f)
            {
                Vector3 offset = UnityEngine.Random.insideUnitSphere * _shakeIntensity;
                offset.z = 0f;
                cameraTransform.localPosition = _cameraRestLocalPos + offset;
                _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, dt * shakeDecay * 2.2f);
            }
            else
            {
                _shakeIntensity = 0f;
                cameraTransform.localPosition = _cameraRestLocalPos;
            }
        }

        private void UpdateActivePour(float dt)
        {
            if (_activeNozzleIndex < 0 || _activeNozzleIndex >= nozzles.Length) return;

            NozzleRig rig = nozzles[_activeNozzleIndex];
            if (rig == null || rig.tipPoint == null || fillBottomPoint == null) return;

            float deltaFill = pourSpeed * dt;
            _currentFill = Mathf.Min(1f, _currentFill + deltaFill);

            if (_pouredLayers.Count == 0 || _pouredLayers[_pouredLayers.Count - 1].colorIndex != _activeNozzleIndex)
            {
                _pouredLayers.Add(new ResinLayerData(_activeNozzleIndex, deltaFill));
            }
            else
            {
                ResinLayerData last = _pouredLayers[_pouredLayers.Count - 1];
                last.fillRatio += deltaFill;
                _pouredLayers[_pouredLayers.Count - 1] = last;
            }

            Vector3 surfaceWorldPos = fillBottomPoint.position + Vector3.up * (_currentFill * jarInnerHeight);
            UpdateLiquidStream(rig, surfaceWorldPos);

            _beadTimer += dt;
            _spiralAngle += spiralAngularSpeed * dt;
            while (_beadTimer >= spiralBeadInterval)
            {
                _beadTimer -= spiralBeadInterval;
                SpawnSpiralBead(_activeNozzleIndex, _currentFill, _spiralAngle);
            }

            if (impactSparkleParticles != null)
            {
                impactSparkleParticles.transform.position = surfaceWorldPos + new Vector3(
                    Mathf.Cos(_spiralAngle) * (spiralRadius * 0.65f),
                    0.04f,
                    Mathf.Sin(_spiralAngle) * (spiralRadius * 0.65f)
                );

                var main = impactSparkleParticles.main;
                main.startColor = Color.Lerp(_activePalette[_activeNozzleIndex], new Color(1f, 0.90f, 0.50f), 0.35f);

                if (!impactSparkleParticles.isPlaying)
                {
                    impactSparkleParticles.Play();
                }
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetPouring(true, _currentFill);
            }

            _hapticTimer += dt;
            if (_hapticTimer >= 0.16f)
            {
                _hapticTimer = 0f;
                TriggerSoftHaptic();
            }

            OnFillProgressChanged?.Invoke(_currentFill);

            if (_currentFill >= 1f)
            {
                StopPour(_activeNozzleIndex);
                OnJarFull?.Invoke();
            }
        }

        private void UpdateLiquidStream(NozzleRig rig, Vector3 surfaceWorldPos)
        {
            if (rig.streamTransform == null) return;

            for (int i = 0; i < nozzles.Length; i++)
            {
                if (nozzles[i] != null && nozzles[i].streamTransform != null)
                {
                    nozzles[i].streamTransform.gameObject.SetActive(i == _activeNozzleIndex);
                }
            }

            Vector3 startPos = rig.tipPoint.position;
            Vector3 endPos = new Vector3(
                Mathf.Lerp(startPos.x, surfaceWorldPos.x, 0.55f),
                surfaceWorldPos.y,
                Mathf.Lerp(startPos.z, surfaceWorldPos.z, 0.55f)
            );

            Vector3 delta = endPos - startPos;
            float dist = Mathf.Max(0.05f, delta.magnitude);

            rig.streamTransform.position = (startPos + endPos) * 0.5f;
            rig.streamTransform.up = -delta.normalized;

            float wobble = 1f + Mathf.Sin(Time.time * 24f) * 0.08f;
            float thickness = 0.098f * wobble;
            rig.streamTransform.localScale = new Vector3(thickness, dist * 0.5f, thickness);
        }

        private void SpawnSpiralBead(int colorIndex, float fillNormalized, float angle)
        {
            if (fillContainer == null || _beadMesh == null) return;

            float yLocal = fillNormalized * jarInnerHeight;
            float taper = Mathf.Lerp(0.92f, 1.04f, fillNormalized);
            float r = spiralRadius * taper;

            Vector3 offsetOuter = new Vector3(Mathf.Cos(angle) * r, yLocal, Mathf.Sin(angle) * r);
            CreateResinBead(colorIndex, offsetOuter, new Vector3(0.56f, 0.23f, 0.56f), angle);

            if (_spawnedBeads.Count % 2 == 0)
            {
                Vector3 offsetCore = new Vector3(Mathf.Cos(angle + 2.1f) * (r * 0.35f), yLocal, Mathf.Sin(angle + 2.1f) * (r * 0.35f));
                CreateResinBead(colorIndex, offsetCore, new Vector3(0.58f, 0.24f, 0.58f), angle);
            }
        }

        private void CreateResinBead(int colorIndex, Vector3 localPos, Vector3 localScale, float angle)
        {
            GameObject bead = new GameObject("ResinCoil");
            bead.transform.SetParent(fillContainer, false);
            bead.transform.localPosition = localPos;
            bead.transform.localScale = localScale;
            bead.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);

            MeshFilter mf = bead.AddComponent<MeshFilter>();
            mf.sharedMesh = _beadMesh;

            MeshRenderer mr = bead.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _resinMaterials[colorIndex] != null ? _resinMaterials[colorIndex] : baseResinMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            _spawnedBeads.Add(bead);
        }

        private void UpdateNozzleSprings(float dt)
        {
            for (int i = 0; i < nozzles.Length; i++)
            {
                NozzleRig rig = nozzles[i];
                if (rig == null || rig.nozzlePivot == null) continue;

                float target = (i == _activeNozzleIndex) ? 1f : 0f;
                float force = (target - rig.currentDrop) * springStiffness;
                rig.springVelocity += force * dt;
                rig.springVelocity *= Mathf.Exp(-springDamping * dt);
                rig.currentDrop += rig.springVelocity * dt;

                rig.nozzlePivot.localPosition = rig.restLocalPos + Vector3.down * (rig.currentDrop * nozzleDropDistance);
            }
        }

        private void UpdateTurntableAndSquash(float dt)
        {
            if (turntablePivot != null)
            {
                float spinSpeed = _isCelebrating
                    ? celebrationSpinSpeed
                    : (IsPouring ? pourTurntableSpeed : baseTurntableSpeed);
                turntablePivot.Rotate(Vector3.up, spinSpeed * dt, Space.World);
            }

            if (jarSquashRoot != null)
            {
                float targetSquash = IsPouring ? -0.024f * (0.5f + 0.5f * Mathf.Sin(Time.time * 16f)) : 0f;
                float force = (targetSquash - _squashAmount) * 180f;
                _squashVelocity += force * dt;
                _squashVelocity *= Mathf.Exp(-14f * dt);
                _squashAmount += _squashVelocity * dt;

                float yScale = 1f + _squashAmount;
                float xzScale = 1f - (_squashAmount * 0.5f);
                jarSquashRoot.localScale = new Vector3(
                    _jarRestScale.x * xzScale,
                    _jarRestScale.y * yScale,
                    _jarRestScale.z * xzScale
                );
            }
        }

        private void HideAllStreams()
        {
            if (nozzles != null)
            {
                for (int i = 0; i < nozzles.Length; i++)
                {
                    if (nozzles[i] != null && nozzles[i].streamTransform != null)
                    {
                        nozzles[i].streamTransform.gameObject.SetActive(false);
                    }
                    if (nozzles[i] != null && nozzles[i].tipMistParticles != null && nozzles[i].tipMistParticles.isPlaying)
                    {
                        nozzles[i].tipMistParticles.Stop();
                    }
                }
            }

            if (impactSparkleParticles != null && impactSparkleParticles.isPlaying)
            {
                impactSparkleParticles.Stop();
            }
        }

        /// <summary>
        /// Doygun, soluk/beyaz görünmeyen, jel/epoksi parlaklığında reçine materyali üretir.
        /// </summary>
        private void ApplyNozzleColor(int index, Color color)
        {
            if (index < 0 || index >= nozzles.Length) return;

            // Rengin doygunluğunu yüksek tutarak cam/jel canlılığını koru
            Color.RGBToHSV(color, out float h, out float s, out float v);
            Color richColor = Color.HSVToRGB(h, Mathf.Clamp(s, 0.86f, 1f), Mathf.Clamp(v, 0.86f, 1f));
            richColor.a = 0.88f;

            Material resinMat = baseResinMaterial != null
                ? new Material(baseResinMaterial)
                : new Material(Shader.Find("Universal Render Pipeline/Lit"));

            resinMat.name = $"Resin_Dynamic_{index}";
            resinMat.color = richColor;
            if (resinMat.HasProperty("_BaseColor")) resinMat.SetColor("_BaseColor", richColor);
            if (resinMat.HasProperty("_Smoothness")) resinMat.SetFloat("_Smoothness", 0.99f);
            if (resinMat.HasProperty("_Metallic")) resinMat.SetFloat("_Metallic", 0.08f);

            // Aşırı parlamadan yumuşak cam/jel iç derinliği ver
            if (resinMat.HasProperty("_EmissionColor"))
            {
                resinMat.EnableKeyword("_EMISSION");
                resinMat.SetColor("_EmissionColor", richColor * 0.07f);
            }

            _resinMaterials[index] = resinMat;

            NozzleRig rig = nozzles[index];
            if (rig == null) return;

            if (rig.streamRenderer != null)
            {
                rig.streamRenderer.sharedMaterial = resinMat;
            }

            if (rig.colorIndicatorRenderer != null)
            {
                rig.colorIndicatorRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", richColor);
                _mpb.SetColor("_Color", richColor);
                _mpb.SetColor("_EmissionColor", richColor * 0.22f);
                rig.colorIndicatorRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void TriggerSoftHaptic()
        {
            if (!enableHaptics) return;
            if (SaveManager.Instance != null && !SaveManager.Instance.HapticsEnabled) return;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
