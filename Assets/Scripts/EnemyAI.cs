using UnityEngine;

public enum EnemyType { Crawler, Hound, Knight, Wraith, Boss }
public enum EnemyState { Idle, Chase, Windup, Attack, Hurt, Dead }

public class EnemyAI : MonoBehaviour
{
    public EnemyType enemyType = EnemyType.Crawler;
    public string enemyName = "Mroczny Pająk Cienia";
    public int maxHealth = 50;
    public int attackPower = 12;
    public float moveSpeed = 3.2f;
    public float attackRange = 1.8f;
    public float attackCooldown = 1.8f;
    public float windupDuration = 0.45f;
    public int xpReward = 35;

    [SerializeField] protected float aggroRange = 13f;
    [SerializeField] protected GameObject telegraphCircle;
    [SerializeField] protected SpriteRenderer spriteRenderer;
    [SerializeField] protected EnemyHealthBar healthBar;

    public float AggroRange => aggroRange;
    public int CurrentHealth { get; protected set; }
    public EnemyState State { get; protected set; } = EnemyState.Idle;
    public bool IsDead => State == EnemyState.Dead;
    public event System.Action<EnemyAI> OnDeath;

    protected Rigidbody rb;
    protected float cooldownTimer = 0.5f;
    protected float windupTimer;
    protected float hurtFlashTimer;
    protected Vector3 initialPosition;

    private SpriteRenderer telegraphRenderer;
    private Vector3 telegraphBaseScale = Vector3.one;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.linearDamping = 6f;
        }
        initialPosition = transform.position;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (healthBar == null) healthBar = GetComponentInChildren<EnemyHealthBar>();
        if (telegraphCircle != null)
        {
            telegraphRenderer = telegraphCircle.GetComponentInChildren<SpriteRenderer>();
            telegraphBaseScale = telegraphCircle.transform.localScale;
        }
    }

    protected virtual void Start() => ResetEnemy();

    public virtual void ResetEnemy()
    {
        CurrentHealth = maxHealth;
        State = EnemyState.Idle;
        cooldownTimer = 0.4f;
        windupTimer = 0f;
        hurtFlashTimer = 0f;
        transform.position = initialPosition;
        if (rb != null) rb.linearVelocity = Vector3.zero;
        if (spriteRenderer != null) spriteRenderer.color = Palette.SpritePreserve;
        gameObject.SetActive(true);
        if (telegraphCircle != null) telegraphCircle.SetActive(false);
        healthBar?.SetHealth(CurrentHealth, maxHealth, true);
    }

    protected virtual void Update()
    {
        if (IsDead || (GameManager.Instance != null && GameManager.Instance.IsGamePaused))
        {
            if (rb != null && GameManager.Instance != null && GameManager.Instance.IsGamePaused)
            {
                rb.linearVelocity = Vector3.zero;
            }
            return;
        }

        float dt = Time.deltaTime;
        if (cooldownTimer > 0f) cooldownTimer -= dt;

        if (hurtFlashTimer > 0f)
        {
            hurtFlashTimer -= dt;
            if (hurtFlashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = Palette.SpritePreserve;
            }
        }

        Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        if (player == null) return;

        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;
        Vector3 dir = dist > 0.001f ? delta / dist : Vector3.zero;

        if (spriteRenderer != null)
        {
            if (dir.x > 0.05f) spriteRenderer.flipX = false;
            else if (dir.x < -0.05f) spriteRenderer.flipX = true;
        }

        switch (State)
        {
            case EnemyState.Idle:
            case EnemyState.Chase:
                if (dist <= aggroRange)
                {
                    if (dist <= attackRange && cooldownTimer <= 0f)
                    {
                        State = EnemyState.Windup;
                        windupTimer = windupDuration;
                        if (rb != null) rb.linearVelocity = Vector3.zero;
                        if (telegraphCircle != null)
                        {
                            telegraphCircle.SetActive(true);
                            telegraphCircle.transform.localScale = telegraphBaseScale * 0.6f;
                        }
                    }
                    else
                    {
                        State = EnemyState.Chase;
                        if (rb != null) rb.linearVelocity = dir * moveSpeed;
                        else transform.position += dir * moveSpeed * dt;
                    }
                }
                else
                {
                    State = EnemyState.Idle;
                    if (rb != null) rb.linearVelocity = Vector3.zero;
                }
                break;

            case EnemyState.Windup:
                if (rb != null) rb.linearVelocity = Vector3.zero;
                windupTimer -= dt;
                UpdateTelegraphPulse();
                if (windupTimer <= 0f) ExecuteAttack();
                break;

            case EnemyState.Hurt:
                windupTimer -= dt;
                if (windupTimer <= 0f) State = EnemyState.Chase;
                break;
        }
    }

    private void UpdateTelegraphPulse()
    {
        if (telegraphCircle == null) return;
        float progress = 1f - Mathf.Clamp01(windupTimer / Mathf.Max(0.05f, windupDuration));
        float scaleFactor = Mathf.Lerp(0.6f, 1.15f, progress);
        telegraphCircle.transform.localScale = telegraphBaseScale * scaleFactor;
        if (telegraphRenderer != null)
        {
            float alpha = Mathf.Lerp(0.45f, 0.92f, progress);
            telegraphRenderer.color = Palette.WithAlpha(Palette.CrimsonBright, alpha);
        }
    }

    protected virtual void ExecuteAttack()
    {
        if (telegraphCircle != null) telegraphCircle.SetActive(false);
        State = EnemyState.Chase;
        cooldownTimer = attackCooldown;

        Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        if (player != null)
        {
            Vector3 flatDelta = player.position - transform.position;
            flatDelta.y = 0f;
            if (flatDelta.magnitude <= attackRange + 0.65f)
            {
                PlayerController.Instance.TakeDamage(attackPower, enemyName);
            }
        }
    }

    public virtual void TakeDamage(int damage, bool isCrit, Vector3 hitDirection)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        SoundManager.Instance?.PlaySound(isCrit ? "crit_hit" : "enemy_hit");
        UIManager.Instance?.SpawnFloatingText(
            transform.position + Vector3.up * 2.0f,
            $"{(isCrit ? "CRIT! " : "")}-{damage}",
            isCrit ? Palette.EmberGold : Palette.BoneParchment
        );

        hurtFlashTimer = 0.14f;
        if (spriteRenderer != null) spriteRenderer.color = Palette.HurtFlash;
        healthBar?.SetHealth(CurrentHealth, maxHealth);

        float knockback = enemyType == EnemyType.Boss ? 1.8f : (isCrit ? 8f : 4.8f);
        Vector3 flatDir = new Vector3(hitDirection.x, 0f, hitDirection.z).normalized;
        if (rb != null) rb.linearVelocity = flatDir * knockback;

        if (telegraphCircle != null) telegraphCircle.SetActive(false);
        State = EnemyState.Hurt;
        windupTimer = 0.18f;
        if (CurrentHealth <= 0) Die();
    }

    public void SetAggroRange(float range) => aggroRange = range;

    public void ConfigureVisuals(SpriteRenderer renderer, GameObject telegraph, EnemyHealthBar hpBar)
    {
        spriteRenderer = renderer;
        telegraphCircle = telegraph;
        healthBar = hpBar;
        if (telegraphCircle != null)
        {
            telegraphRenderer = telegraphCircle.GetComponentInChildren<SpriteRenderer>();
            telegraphBaseScale = telegraphCircle.transform.localScale;
        }
    }

    protected virtual void Die()
    {
        State = EnemyState.Dead;
        if (rb != null) rb.linearVelocity = Vector3.zero;
        SoundManager.Instance?.PlaySound("heavy_hit");
        if (telegraphCircle != null) telegraphCircle.SetActive(false);
        healthBar?.SetHealth(0, maxHealth, true);
        VFXManager.Instance?.PlayDeathBurst(transform.position, enemyType == EnemyType.Boss);
        CharacterProgression.Instance?.AddXP(xpReward, enemyName);
        InventoryAndEquipment.Instance?.SpawnLootDrop(transform.position, enemyType);
        GameManager.Instance?.OnEnemyDefeated(this);
        OnDeath?.Invoke(this);
        gameObject.SetActive(false);
    }
}
