using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace CareerQuest.UI
{
    // Scene-owned overlay beneath the persistent dialogue, HUD and touch controls.
    public sealed class AlarmOverlay : MonoBehaviour
    {
        [SerializeField] private Color _tint = new Color(0.38f, 0.005f, 0.015f, 1);
        [SerializeField, Range(0, 1)] private float _minAlpha = 0.12f;
        [SerializeField, Range(0, 1)] private float _maxAlpha = 0.4f;
        [SerializeField, Min(0.1f)] private float _pulseDuration = 1.3f;
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.25f;
        private GameObject _overlay;
        private Image _image;
        private bool _alarmed;
        private float _fade;
        private float _elapsed;

        public void StartAlarm()
        {
            if (_alarmed) return;
            if (_overlay == null) CreateOverlay();
            _alarmed = true;
            _elapsed = 0;
            // Make the first warning line visibly red immediately, then finish fading in.
            _fade = Mathf.Max(_fade, 0.35f);
            var color = _tint;
            color.a *= _maxAlpha * _fade;
            _image.color = color;
            _overlay.SetActive(isActiveAndEnabled);
        }

        public void StopAlarm() => _alarmed = false;

        private void CreateOverlay()
        {
            _overlay = new GameObject("Alarm Overlay", typeof(RectTransform), typeof(Canvas));
            _overlay.transform.SetParent(transform, false);
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var uiCanvas = UIRoot.Instance.Canvas;
            canvas.sortingLayerID = uiCanvas.sortingLayerID;
            canvas.sortingOrder = uiCanvas.sortingOrder - 1;

            var fill = new GameObject("Dark Red Filter", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(_overlay.transform, false);
            var rect = fill.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _image = fill.GetComponent<Image>();
            _image.raycastTarget = false;
            _image.color = Color.clear;
            // No GraphicRaycaster: the filter cannot intercept UI input.
        }

        private void Update()
        {
            if (_image == null) return;
            float delta = Time.unscaledDeltaTime;
            _fade = Mathf.MoveTowards(_fade, _alarmed ? 1 : 0, delta / Mathf.Max(0.01f, _fadeDuration));
            _elapsed += delta;
            float pulse = (1 + Mathf.Cos(_elapsed * 2 * Mathf.PI / Mathf.Max(0.1f, _pulseDuration))) * 0.5f;
            var color = _tint;
            color.a *= Mathf.Lerp(_minAlpha, _maxAlpha, pulse) * _fade;
            _image.color = color;
            if (!_alarmed && _fade <= 0) _overlay.SetActive(false);
        }

        private void OnDisable()
        {
            if (_overlay != null) _overlay.SetActive(false);
        }

        private void OnEnable()
        {
            if (_overlay != null) _overlay.SetActive(_alarmed || _fade > 0);
        }
    }
}
