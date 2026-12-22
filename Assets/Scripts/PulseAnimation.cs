using UnityEngine;

namespace GlasFlow
{
    /// <summary>
    /// Buton veya başlık gibi arayüz elemanlarına yumuşak nefes alma (pulse) animasyonu ekler.
    /// </summary>
    public class PulseAnimation : MonoBehaviour
    {
        [SerializeField] private float speed = 2.6f;
        [SerializeField] private float amplitude = 0.055f;

        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float scale = 1f + Mathf.Sin(Time.unscaledTime * speed) * amplitude;
            transform.localScale = _baseScale * scale;
        }
    }
}
