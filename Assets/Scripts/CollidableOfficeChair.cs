using System.Collections;
using UnityEngine;

public class CollidableOfficeChair : MonoBehaviour
{
    public float pushForce = 20.0f; // Force to push the chair
    [SerializeField, Min(0)] private float _lifetime = 3f;
    [SerializeField, Min(0)] private float _fadeDuration = 0.5f;

    private Rigidbody2D rb;

    IEnumerator Start()
    {
        rb = GetComponent<Rigidbody2D>();
        PushChair();

        yield return new WaitForSeconds(_lifetime);

        // Stop blocking immediately when the fade begins, including all parts
        // of the chair's compound collider.
        foreach (var chairCollider in GetComponentsInChildren<Collider2D>(true))
            chairCollider.enabled = false;
        rb.simulated = false;

        var sprites = GetComponentsInChildren<SpriteRenderer>(true);
        var colors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;
        float elapsed = 0;
        while (elapsed < _fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = 1 - Mathf.Clamp01(elapsed / _fadeDuration);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color color = colors[i];
                color.a *= alpha;
                sprites[i].color = color;
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    public void PushChair()
    {
        // Push the chair horizontally
        rb.AddForce(Vector2.left * pushForce, ForceMode2D.Impulse);
    }

    // Destroy the chair after it leaves the screen
    private void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}
