using TMPro;
using UnityEngine;

/// <summary>
/// Animates floating combat, XP, and pickup text rising toward the sky and fading out.
/// </summary>
public class FloatingTextBehaviour : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private float lifetime = 0.9f;
    [SerializeField] private float riseHeight = 1.35f;

    private float elapsed;
    private Vector3 startPos;
    private Color baseColor;
    private bool initialized;

    public void Initialize(string text, Color color)
    {
        if (label == null) label = GetComponentInChildren<TMP_Text>();
        startPos = transform.position;
        baseColor = color;
        elapsed = 0f;
        initialized = true;

        if (label != null)
        {
            label.text = text;
            label.color = baseColor;
        }

        transform.localScale = Vector3.one * 0.4f;
        FaceCamera();
    }

    private void Awake()
    {
        if (label == null) label = GetComponentInChildren<TMP_Text>();
    }

    private void Start()
    {
        if (!initialized)
        {
            startPos = transform.position;
            baseColor = label != null ? label.color : Palette.BoneParchment;
        }
    }

    private void LateUpdate()
    {
        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / lifetime);

        float pop = progress < 0.2f
            ? Ease.OutBack(progress / 0.2f)
            : 1f;
        transform.localScale = Vector3.one * Mathf.Max(0.01f, pop);

        float rise = Ease.OutCubic(progress) * riseHeight;
        transform.position = startPos + Vector3.up * rise;

        if (label != null)
        {
            float alpha = progress > 0.55f ? 1f - ((progress - 0.55f) / 0.45f) : 1f;
            label.color = Palette.WithAlpha(baseColor, alpha);
        }

        FaceCamera();

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void FaceCamera()
    {
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}
