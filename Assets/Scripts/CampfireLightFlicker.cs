using UnityEngine;

/// <summary>
/// Animates firelight intensity and range smoothly for campfires and boss braziers.
/// </summary>
public class CampfireLightFlicker : MonoBehaviour
{
    [SerializeField] private Light targetLight;
    [SerializeField] private float baseIntensity = 2.8f;
    [SerializeField] private float intensityVariance = 0.55f;
    [SerializeField] private float flickerSpeed = 7.5f;

    private float seed;

    private void Awake()
    {
        if (targetLight == null) targetLight = GetComponent<Light>();
        seed = Random.Range(0f, 100f);
    }

    private void Update()
    {
        if (targetLight == null || !targetLight.enabled) return;
        float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
        float offset = (noise - 0.5f) * 2f * intensityVariance;
        targetLight.intensity = Mathf.Max(0.2f, baseIntensity + offset);
    }
}
