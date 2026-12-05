using UnityEngine;

/// <summary>
/// Tilts 2D paper-cutout sprites toward the 2.5D camera and drives subtle motion life:
/// walking bob, dodge squash/stretch, idle breathing, and soft wind sway on flora.
/// </summary>
public class BillboardSprite : MonoBehaviour
{
    [SerializeField] private bool lockPitchOnly = true;
    [SerializeField] private float tiltAngle = 35f;
    [SerializeField] private float bobSpeed = 16f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private Transform spriteTransform;
    [SerializeField] private bool enableIdleBreath = false;
    [SerializeField] private bool enableWindSway = false;
    [SerializeField] private bool disableWalkBob = false;
    [SerializeField] private float breathAmplitude = 0.025f;
    [SerializeField] private float swayAmplitude = 1.6f;

    private Vector3 initialLocalScale;
    private Vector3 initialLocalPosition;
    private PlayerController player;
    private Rigidbody playerRb;
    private float wobbleTimer;
    private float phaseSeed;

    private void Awake()
    {
        phaseSeed = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Start()
    {
        if (spriteTransform == null) spriteTransform = transform;
        initialLocalScale = spriteTransform.localScale;
        initialLocalPosition = spriteTransform.localPosition;
        player = GetComponentInParent<PlayerController>();
        if (player != null) playerRb = player.GetComponent<Rigidbody>();
    }

    public void Configure(Transform targetSprite, bool breath, bool windSway, float pitch = 35f, bool noWalkBob = false)
    {
        spriteTransform = targetSprite;
        enableIdleBreath = breath;
        enableWindSway = windSway;
        tiltAngle = pitch;
        disableWalkBob = noWalkBob;
    }

    private void LateUpdate()
    {
        float swayAngle = enableWindSway
            ? Mathf.Sin(Time.time * 1.4f + phaseSeed) * swayAmplitude
            : 0f;

        if (Camera.main != null)
        {
            if (lockPitchOnly)
            {
                transform.rotation = Quaternion.Euler(tiltAngle, 0f, swayAngle);
            }
            else
            {
                transform.rotation = Camera.main.transform.rotation * Quaternion.Euler(0f, 0f, swayAngle);
            }
        }
        else if (enableWindSway)
        {
            transform.rotation = Quaternion.Euler(tiltAngle, 0f, swayAngle);
        }

        if (player != null)
        {
            bool isMoving = playerRb != null && playerRb.linearVelocity.sqrMagnitude > 0.3f;
            if (!disableWalkBob && isMoving && !player.IsDodging)
            {
                wobbleTimer += Time.deltaTime * bobSpeed;
                float bobOffset = Mathf.Abs(Mathf.Sin(wobbleTimer)) * bobHeight;
                spriteTransform.localPosition = initialLocalPosition + new Vector3(0f, bobOffset, 0f);
            }
            else
            {
                wobbleTimer = 0f;
                spriteTransform.localPosition = initialLocalPosition;
            }

            float breathScale = (!isMoving && !player.IsAttacking && !player.IsDodging)
                ? 1f + Mathf.Sin(Time.time * 3.77f + phaseSeed) * 0.018f
                : 1f;
            float scaleX = Mathf.Abs(initialLocalScale.x) * player.FacingDirection * (player.IsDodging ? 1.25f : 1f);
            float scaleY = initialLocalScale.y * (player.IsDodging ? 0.72f : breathScale);
            spriteTransform.localScale = new Vector3(scaleX, scaleY, initialLocalScale.z);
        }
        else if (enableIdleBreath && spriteTransform != null)
        {
            float breath = 1f + Mathf.Sin(Time.time * 3.2f + phaseSeed) * breathAmplitude;
            spriteTransform.localScale = new Vector3(
                initialLocalScale.x,
                initialLocalScale.y * breath,
                initialLocalScale.z
            );
        }
    }
}
