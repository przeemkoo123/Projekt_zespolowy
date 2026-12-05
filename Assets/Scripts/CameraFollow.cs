using UnityEngine;

/// <summary>
/// 2.5D isometric-angled follow camera with negative Z offset (looking +Z),
/// subtle title-screen clearing drift, gameplay look-ahead, and trauma shake.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 12.5f, -13.5f);
    [SerializeField] private float followSpeed = 6.5f;
    [SerializeField] private float lookAheadDistance = 1.25f;

    private float shakeTrauma;
    private Vector3 currentLookAhead;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (target == null && PlayerController.Instance != null)
        {
            target = PlayerController.Instance.transform;
        }
        SnapToTarget();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = target.position + offset;
        transform.LookAt(target.position + Vector3.up * 1.1f);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            if (PlayerController.Instance != null) target = PlayerController.Instance.transform;
            else return;
        }

        Vector3 desiredTargetPos = target.position;
        bool isTitle = GameManager.Instance != null && GameManager.Instance.State == GameState.Title;

        if (isTitle)
        {
            float t = Time.unscaledTime * 0.35f;
            Vector3 titleDrift = new Vector3(Mathf.Sin(t) * 1.8f, 0.4f, Mathf.Cos(t * 0.7f) * 1.2f + 1.5f);
            Vector3 titleCamPos = target.position + offset + titleDrift;
            transform.position = Vector3.Lerp(transform.position, titleCamPos, 2.5f * Time.unscaledDeltaTime);
            transform.LookAt(desiredTargetPos + new Vector3(0f, 1.3f, 2.5f));
            return;
        }

        Vector3 desiredAhead = Vector3.zero;
        if (PlayerController.Instance != null)
        {
            desiredAhead = PlayerController.Instance.AimDirection * lookAheadDistance;
        }
        currentLookAhead = Vector3.Lerp(currentLookAhead, desiredAhead, 4f * Time.deltaTime);

        Vector3 targetCamPos = desiredTargetPos + currentLookAhead + offset;
        transform.position = Vector3.Lerp(transform.position, targetCamPos, followSpeed * Time.deltaTime);

        if (shakeTrauma > 0f)
        {
            shakeTrauma = Mathf.Max(0f, shakeTrauma - Time.unscaledDeltaTime * 2.5f);
            float amt = shakeTrauma * shakeTrauma * 0.7f;
            transform.position += new Vector3(
                (Random.value - 0.5f) * amt,
                (Random.value - 0.5f) * amt,
                (Random.value - 0.5f) * amt
            );
        }

        transform.LookAt(desiredTargetPos + currentLookAhead * 0.35f + Vector3.up * 1.0f);
    }

    public void TriggerShake(float trauma)
    {
        shakeTrauma = Mathf.Max(shakeTrauma, Mathf.Clamp01(trauma));
    }
}
