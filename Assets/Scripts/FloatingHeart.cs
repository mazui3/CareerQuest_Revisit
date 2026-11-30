using System.Collections;
using UnityEngine;

public sealed class FloatingHeart : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float _fadeInDuration = 0.2f;
    [SerializeField, Min(0)] private float _holdDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float _fadeOutDuration = 0.6f;
    [SerializeField] private float _riseDistance = 1f;
    private SpriteRenderer[] _renderers;
    private Color[] _colors;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _colors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _colors[i] = _renderers[i].color;
        SetAlpha(0);
    }

    private IEnumerator Start()
    {
        Vector3 start = transform.position;
        float fadeIn = Mathf.Max(0.01f, _fadeInDuration);
        float fadeOut = Mathf.Max(0.01f, _fadeOutDuration);
        float fadeOutStart = fadeIn + Mathf.Max(0, _holdDuration);
        float duration = fadeOutStart + fadeOut;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float alpha = elapsed < fadeIn ? elapsed / fadeIn :
                elapsed < fadeOutStart ? 1 : 1 - (elapsed - fadeOutStart) / fadeOut;
            SetAlpha(Mathf.Clamp01(alpha));
            transform.position = start + Vector3.up * (_riseDistance * Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }
        Destroy(gameObject);
    }

    private void SetAlpha(float alpha)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            var color = _colors[i];
            color.a *= alpha;
            _renderers[i].color = color;
        }
    }
}
