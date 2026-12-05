using UnityEngine;

/// <summary>
/// Compact world-space billboarded health bar rendered above non-boss enemies.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private GameObject rootContainer;
    [SerializeField] private Transform fillTransform;
    [SerializeField] private SpriteRenderer fillRenderer;
    [SerializeField] private SpriteRenderer backgroundRenderer;

    private float targetFill = 1f;
    private float currentFill = 1f;
    private float fullScaleX = 1f;
    private float spriteUnitWidth = 1f;

    private void Awake()
    {
        if (fillTransform != null)
        {
            fullScaleX = Mathf.Abs(fillTransform.localScale.x);
            if (fullScaleX < 0.01f) fullScaleX = 1f;
        }
        if (fillRenderer != null && fillRenderer.sprite != null)
        {
            spriteUnitWidth = Mathf.Max(0.001f, fillRenderer.sprite.bounds.size.x);
        }

        if (backgroundRenderer != null) backgroundRenderer.color = Palette.VoidInkScrim;
        if (fillRenderer != null) fillRenderer.color = Palette.CrimsonBlood;
        SetHealth(1, 1, true);
    }

    public void SetHealth(int current, int max, bool immediate = false)
    {
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        targetFill = ratio;
        if (immediate) currentFill = ratio;

        if (rootContainer != null)
        {
            bool visible = current > 0 && current < max;
            rootContainer.SetActive(visible);
        }

        ApplyFill();
    }

    private void LateUpdate()
    {
        if (rootContainer != null && !rootContainer.activeSelf) return;

        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }

        if (!Mathf.Approximately(currentFill, targetFill))
        {
            currentFill = Mathf.MoveTowards(currentFill, targetFill, Time.deltaTime * 4f);
            ApplyFill();
        }
    }

    private void ApplyFill()
    {
        if (fillTransform == null) return;
        Vector3 s = fillTransform.localScale;
        s.x = fullScaleX * Mathf.Max(0f, currentFill);
        fillTransform.localScale = s;

        Vector3 lp = fillTransform.localPosition;
        lp.x = -((fullScaleX - s.x) * spriteUnitWidth) * 0.5f;
        fillTransform.localPosition = lp;
    }
}
