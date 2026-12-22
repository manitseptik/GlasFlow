using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlasFlow
{
    /// <summary>
    /// Ekran altındaki parlak döküm butonları için basılı tutma (hold) kontrolcüsü.
    /// Basıldığında yaylı küçülme/içe göçme (scale juice) uygular ve PourController'ı tetikler.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PourHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private int colorIndex;
        [SerializeField] private PourController pourController;
        [SerializeField] private Image colorFillImage;
        [SerializeField] private Image glowRingImage;

        [Header("Scale Juice Ayarları")]
        [SerializeField] private float pressedScale = 0.88f;
        [SerializeField] private float animSpeed = 16f;

        private bool _isHeld;
        private Vector3 _restScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;

        private void Awake()
        {
            _restScale = transform.localScale;
            _targetScale = _restScale;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.deltaTime * animSpeed);

            if (glowRingImage != null)
            {
                Color c = glowRingImage.color;
                float targetAlpha = _isHeld ? 0.92f : 0.35f;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 14f);
                glowRingImage.color = c;
            }
        }

        public void Initialize(int index, PourController controller)
        {
            colorIndex = index;
            pourController = controller;
        }

        public void SetButtonColor(Color color)
        {
            // Yüksek kontrastlı canlı renk doygunluğunu koru
            Color.RGBToHSV(color, out float h, out float s, out float v);
            Color rich = Color.HSVToRGB(h, Mathf.Clamp(s, 0.88f, 1f), Mathf.Clamp(v, 0.88f, 1f));

            if (colorFillImage != null)
            {
                colorFillImage.color = rich;
            }

            if (glowRingImage != null)
            {
                Color silverTint = Color.Lerp(new Color(0.86f, 0.89f, 0.94f), rich, 0.14f);
                silverTint.a = _isHeld ? 1.0f : 0.92f;
                glowRingImage.color = silverTint;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHeld = true;
            _targetScale = _restScale * pressedScale;

            if (pourController != null)
            {
                pourController.StartPour(colorIndex);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseButton();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isHeld)
            {
                ReleaseButton();
            }
        }

        private void OnDisable()
        {
            if (_isHeld)
            {
                ReleaseButton();
            }
        }

        private void ReleaseButton()
        {
            _isHeld = false;
            _targetScale = _restScale;

            if (pourController != null)
            {
                pourController.StopPour(colorIndex);
            }
        }
    }
}
