using DG.Tweening;
using UnityEngine;

namespace CareerQuest.UI
{
    internal sealed class PanelMotion
    {
        private readonly GameObject _content;
        private CanvasGroup _group;
        private readonly Vector3 _scale;
        private readonly Vector3 _position;
        private Sequence _sequence;
        private bool _visible;
        private bool _initialized;
        public PanelMotion(GameObject content)
        {
            if (content == null) throw new System.ArgumentNullException(nameof(content));
            _content = content;
            _scale = content.transform.localScale;
            _position = content.transform.localPosition;
            EnsureGroup();
        }
        public void SetVisible(bool visible)
        {
            if (!EnsureGroup()) return;
            if (_initialized && _visible == visible) return;
            _sequence?.Kill();
            _visible = visible;
            if (!_initialized && !visible) { _content.SetActive(false); _initialized = true; return; }
            _initialized = true;
            _group.blocksRaycasts = visible;
            _group.interactable = visible;
            if (visible)
            {
                _content.SetActive(true);
                _group.alpha = 0;
                _content.transform.localScale = _scale * 0.96f;
                _content.transform.localPosition = _position + Vector3.down * 64f;
                _sequence = DOTween.Sequence().SetUpdate(true)
                    .Append(_group.DOFade(1, 0.18f))
                    .Join(_content.transform.DOScale(_scale, 0.22f).SetEase(Ease.OutCubic))
                    .Join(_content.transform.DOLocalMove(_position, 0.3f).SetEase(Ease.OutCubic));
            }
            else
                _sequence = DOTween.Sequence().SetUpdate(true).Append(_group.DOFade(0, 0.12f))
                    .OnComplete(() => { if (_content != null) _content.SetActive(false); });
        }
        private bool EnsureGroup()
        {
            if (_content == null) return false;
            // Unity's missing/destroyed component wrappers need Unity-aware null checks.
            if (_group == null)
            {
                _sequence?.Kill();
                _sequence = null;
                _initialized = false;
                if (!_content.TryGetComponent(out _group)) _group = _content.AddComponent<CanvasGroup>();
            }
            return _group != null;
        }
        public void Reset()
        {
            _sequence?.Kill();
            _sequence = null;
            if (_content == null) return;
            _content.transform.localScale = _scale;
            _content.transform.localPosition = _position;
            // Teardown must not recreate a component that has already been destroyed.
            if (_group != null) _group.alpha = 1;
            _initialized = false;
        }
    }
}
