using UnityEngine;

/// <summary>
/// Expanding shockwave ring spawned by Boss Malakor in Phases 2 and 3.
/// </summary>
public class ShockwaveRing : MonoBehaviour
{
    [SerializeField] private float startScale = 1.2f;
    [SerializeField] private float endScale = 13.5f;
    [SerializeField] private float duration = 0.85f;
    [SerializeField] private int damage = 28;
    [SerializeField] private SpriteRenderer ringRenderer;

    private float elapsed;
    private bool hasHitPlayer;
    private Color baseColor;

    private void Awake()
    {
        if (ringRenderer == null) ringRenderer = GetComponentInChildren<SpriteRenderer>();
        baseColor = Palette.EmberFlame;
        transform.position = new Vector3(transform.position.x, 0.1f, transform.position.z);
        transform.localScale = Vector3.one * startScale;
        if (ringRenderer != null) ringRenderer.color = baseColor;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float eased = Ease.OutCubic(t);
        float currentScale = Mathf.Lerp(startScale, endScale, eased);
        transform.localScale = Vector3.one * currentScale;

        if (ringRenderer != null)
        {
            float alpha = t < 0.7f ? 0.9f : Mathf.Lerp(0.9f, 0f, (t - 0.7f) / 0.3f);
            ringRenderer.color = Palette.WithAlpha(baseColor, alpha);
        }

        if (!hasHitPlayer && PlayerController.Instance != null)
        {
            float ringRadius = currentScale * 0.52f;
            Vector3 pPos = PlayerController.Instance.transform.position;
            Vector2 delta = new Vector2(pPos.x - transform.position.x, pPos.z - transform.position.z);
            float dist = delta.magnitude;
            if (Mathf.Abs(dist - ringRadius) <= 1.05f && !PlayerController.Instance.IsDodging)
            {
                hasHitPlayer = true;
                PlayerController.Instance.TakeDamage(damage, "Fala Uderzeniowa Malakora");
            }
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
