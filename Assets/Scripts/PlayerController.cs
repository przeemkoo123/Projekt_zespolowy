using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Header("Movement Settings")]
    [SerializeField] private float baseMoveSpeed = 6.4f;
    [SerializeField] private float acceleration = 16f;
    [SerializeField] private float dodgeSpeed = 13.5f;
    [SerializeField] private float dodgeDuration = 0.30f;
    [SerializeField] private float dodgeStaminaCost = 25f;

    [Header("Combat Settings")]
    [SerializeField] private float baseAttackCooldown = 0.40f;
    [SerializeField] private float attackArcRange = 3.5f;
    [SerializeField] private float attackArcAngle = 110f;
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private Transform slashEffectTransform;
    [SerializeField] private SpriteRenderer slashSpriteRenderer;

    [Header("Sprite Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator spriteAnimator;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite runSprite;
    [SerializeField] private Sprite attackSprite;
    [SerializeField] private Sprite hurtSprite;

    [Header("Vitality & Stamina")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 30f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth { get; private set; }
    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsDodging { get; private set; }
    public bool IsAttacking { get; private set; }
    public Vector3 AimDirection { get; private set; } = Vector3.forward;
    public int FacingDirection { get; private set; } = 1;

    public int TotalDefense
    {
        get
        {
            int endurance = CharacterProgression.Instance != null ? CharacterProgression.Instance.Endurance : 0;
            int armorDef = equippedArmor != null ? equippedArmor.defensePower : 0;
            return armorDef + (endurance * 2);
        }
    }

    public float EffectiveMoveSpeed
    {
        get
        {
            float agilityBonus = CharacterProgression.Instance != null ? CharacterProgression.Instance.Agility : 0;
            float weaponSpeed = equippedWeapon != null ? equippedWeapon.speedBonus * 10f : 0f;
            float armorSpeed = equippedArmor != null ? equippedArmor.speedBonus * 10f : 0f;
            return baseMoveSpeed + weaponSpeed + armorSpeed + (agilityBonus * 0.35f);
        }
    }

    private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
    private static readonly int AnimIsDodging = Animator.StringToHash("IsDodging");
    private static readonly int AnimAttack = Animator.StringToHash("Attack");

    private Rigidbody rb;
    private float attackCooldownTimer;
    private float dodgeTimer;
    private float attackVisualTimer;
    private float slashVisualTimer;
    private float hurtVisualTimer;
    private float invulnTimer;
    private float runFrameTimer;
    private bool runFrameToggle;
    private Vector3 movementInput;
    private Vector3 currentVelocity;
    private Vector3 baselineSpriteScale = Vector3.one;
    private Coroutine pickupPopRoutine;

    public Item equippedWeapon;
    public Item equippedArmor;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteAnimator == null) spriteAnimator = GetComponentInChildren<Animator>();
        if (spriteRenderer != null) baselineSpriteScale = spriteRenderer.transform.localScale;
        if (slashSpriteRenderer == null && slashEffectTransform != null)
        {
            slashSpriteRenderer = slashEffectTransform.GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        RecalculateStats();
        CurrentHealth = MaxHealth;
        CurrentStamina = maxStamina;
        if (slashEffectTransform != null) slashEffectTransform.gameObject.SetActive(false);
        if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused)
        {
            if (spriteAnimator != null && spriteAnimator.runtimeAnimatorController != null)
            {
                spriteAnimator.SetBool(AnimIsMoving, false);
                spriteAnimator.SetBool(AnimIsDodging, false);
            }
            return;
        }

        float dt = Time.deltaTime;
        if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;
        if (invulnTimer > 0f) invulnTimer -= dt;
        if (hurtVisualTimer > 0f) hurtVisualTimer -= dt;

        if (attackVisualTimer > 0f)
        {
            attackVisualTimer -= dt;
            if (attackVisualTimer <= 0f) IsAttacking = false;
        }

        if (slashVisualTimer > 0f)
        {
            slashVisualTimer -= dt;
            if (slashVisualTimer <= 0f && slashEffectTransform != null)
            {
                slashEffectTransform.gameObject.SetActive(false);
            }
        }

        if (dodgeTimer > 0f)
        {
            dodgeTimer -= dt;
            if (dodgeTimer <= 0f) IsDodging = false;
        }
        else
        {
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenRate * dt);
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        movementInput = new Vector3(h, 0f, v).normalized;

        if (movementInput.sqrMagnitude > 0.01f)
        {
            AimDirection = movementInput;
            if (movementInput.x > 0.05f) FacingDirection = 1;
            else if (movementInput.x < -0.05f) FacingDirection = -1;
        }

        if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.K)) && !IsDodging && CurrentStamina >= dodgeStaminaCost)
        {
            PerformDodge();
        }

        if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0)) && !IsAttacking && attackCooldownTimer <= 0f)
        {
            PerformAttack();
        }

        UpdatePlayerSprite(dt);
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }
        if (IsDodging) return;

        Vector3 targetVelocity = movementInput * EffectiveMoveSpeed;
        currentVelocity = Vector3.Lerp(currentVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
        rb.linearVelocity = currentVelocity;
    }

    private void UpdatePlayerSprite(float dt)
    {
        if (spriteRenderer == null) return;

        spriteRenderer.color = hurtVisualTimer > 0f
            ? Palette.HurtFlash
            : (IsDodging ? Palette.WithAlpha(Palette.MoonCyan, 0.78f) : Palette.SpritePreserve);

        if (spriteAnimator != null && spriteAnimator.runtimeAnimatorController != null)
        {
            bool isMoving = movementInput.sqrMagnitude > 0.01f || (!IsDodging && rb != null && rb.linearVelocity.sqrMagnitude > 0.5f);
            spriteAnimator.SetBool(AnimIsMoving, isMoving);
            spriteAnimator.SetBool(AnimIsDodging, IsDodging);
            return;
        }

        if (hurtVisualTimer > 0f && hurtSprite != null)
        {
            spriteRenderer.sprite = hurtSprite;
            return;
        }

        if (attackVisualTimer > 0f && attackSprite != null)
        {
            spriteRenderer.sprite = attackSprite;
            return;
        }

        if (movementInput.sqrMagnitude > 0.01f && runSprite != null)
        {
            runFrameTimer += dt;
            if (runFrameTimer >= 0.14f)
            {
                runFrameTimer = 0f;
                runFrameToggle = !runFrameToggle;
            }
            spriteRenderer.sprite = runFrameToggle ? runSprite : (idleSprite != null ? idleSprite : runSprite);
        }
        else if (idleSprite != null)
        {
            runFrameTimer = 0f;
            spriteRenderer.sprite = idleSprite;
        }
    }

    public void PerformDodge()
    {
        IsAttacking = false;
        attackVisualTimer = 0f;
        if (spriteAnimator != null) spriteAnimator.ResetTrigger(AnimAttack);

        IsDodging = true;
        dodgeTimer = dodgeDuration;
        CurrentStamina = Mathf.Max(0f, CurrentStamina - dodgeStaminaCost);
        Vector3 rollDir = movementInput.sqrMagnitude > 0.01f ? movementInput : new Vector3(FacingDirection, 0f, 0f);
        currentVelocity = rollDir * dodgeSpeed;
        rb.linearVelocity = currentVelocity;
        SoundManager.Instance?.PlaySound("dodge");
        VFXManager.Instance?.PlayDodgeDust(transform.position);
        UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.8f, "UNIK!", Palette.MoonCyan);
    }

    public void PerformAttack()
    {
        IsAttacking = true;
        attackVisualTimer = 0.40f;
        float agilityBonus = CharacterProgression.Instance != null ? CharacterProgression.Instance.Agility : 0;
        attackCooldownTimer = Mathf.Max(0.26f, baseAttackCooldown - (agilityBonus * 0.02f));
        if (spriteAnimator != null && spriteAnimator.runtimeAnimatorController != null)
        {
            spriteAnimator.SetTrigger(AnimAttack);
        }
        SoundManager.Instance?.PlaySound("slash");

        bool isCrit = RollCrit();
        int damage = CalculateAttackDamage(isCrit);

        if (slashEffectTransform != null)
        {
            slashEffectTransform.gameObject.SetActive(true);
            slashEffectTransform.position = transform.position + AimDirection * 1.65f + Vector3.up * 0.75f;
            float angle = Mathf.Atan2(AimDirection.x, AimDirection.z) * Mathf.Rad2Deg;
            slashEffectTransform.rotation = Quaternion.Euler(70f, angle, 45f);
            slashEffectTransform.localScale = Vector3.one * (isCrit ? 1.45f : 1.25f);
            if (slashSpriteRenderer != null)
            {
                slashSpriteRenderer.color = isCrit ? Palette.EmberGold : Palette.BoneParchment;
            }
            slashVisualTimer = 0.22f;
        }

        int mask = enemyLayerMask.value != 0 ? enemyLayerMask.value : LayerMask.GetMask("Enemy");
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, attackArcRange, mask);
        bool hitAny = false;

        foreach (var col in hitColliders)
        {
            EnemyAI enemy = col.GetComponent<EnemyAI>() ?? col.GetComponentInParent<EnemyAI>();
            if (enemy == null || enemy.IsDead) continue;

            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;
            float flatDist = toEnemy.magnitude;
            float minDot = Mathf.Cos(attackArcAngle * 0.5f * Mathf.Deg2Rad);
            if (flatDist <= 1.35f || (flatDist > 0.01f && Vector3.Dot(AimDirection, toEnemy.normalized) >= minDot))
            {
                hitAny = true;
                Vector3 knockDir = flatDist > 0.01f ? toEnemy.normalized : AimDirection;
                enemy.TakeDamage(damage, isCrit, knockDir);
                VFXManager.Instance?.PlayHitBurst(enemy.transform.position, isCrit);
            }
        }

        if (hitAny)
        {
            CameraFollow.Instance?.TriggerShake(isCrit ? 0.45f : 0.25f);
            GameManager.Instance?.TriggerHitStop(isCrit ? 0.065f : 0.04f);
        }
    }

    private bool RollCrit()
    {
        float strength = CharacterProgression.Instance != null ? CharacterProgression.Instance.Strength : 0;
        float weaponCrit = equippedWeapon != null ? equippedWeapon.critBonus : 0f;
        return Random.value < Mathf.Clamp(0.10f + weaponCrit + (strength * 0.015f), 0f, 0.85f);
    }

    public int CalculateAttackDamage(bool isCrit)
    {
        int baseAtk = 10;
        int weaponAtk = equippedWeapon != null ? equippedWeapon.attackPower : 0;
        int strength = CharacterProgression.Instance != null ? CharacterProgression.Instance.Strength : 0;
        int total = baseAtk + weaponAtk + (strength * 3);
        if (isCrit) total = Mathf.RoundToInt(total * 1.75f);
        return total;
    }

    public void TakeDamage(int rawDamage, string sourceName)
    {
        if (CurrentHealth <= 0f) return;
        if (IsDodging)
        {
            UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2f, "UNIK!", Palette.HealEmerald);
            return;
        }
        if (invulnTimer > 0f) return;

        int totalDef = TotalDefense;
        float mitigation = (float)totalDef / (totalDef + 50f);
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * (1f - mitigation)));

        invulnTimer = 0.45f;
        hurtVisualTimer = 0.28f;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        CameraFollow.Instance?.TriggerShake(0.42f);
        SoundManager.Instance?.PlaySound("player_hurt");
        VFXManager.Instance?.PlayHitBurst(transform.position, false);
        UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.1f, $"-{finalDamage}", Palette.CrimsonBright);
        if (CurrentHealth <= 0f) Die();
    }

    public void Heal(float amount)
    {
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.1f, $"+{Mathf.RoundToInt(amount)} HP", Palette.HealEmerald);
    }

    public void FullHeal()
    {
        CurrentHealth = MaxHealth;
        CurrentStamina = maxStamina;
    }

    public void TeleportTo(Vector3 pos)
    {
        transform.position = pos;
        if (rb != null)
        {
            rb.position = pos;
            rb.linearVelocity = Vector3.zero;
        }
        currentVelocity = Vector3.zero;
        Physics.SyncTransforms();
    }

    public void ClearAllTimers()
    {
        IsDodging = false;
        IsAttacking = false;
        attackCooldownTimer = 0f;
        dodgeTimer = 0f;
        attackVisualTimer = 0f;
        slashVisualTimer = 0f;
        hurtVisualTimer = 0f;
        invulnTimer = 0f;
        currentVelocity = Vector3.zero;
        if (rb != null) rb.linearVelocity = Vector3.zero;
        if (slashEffectTransform != null) slashEffectTransform.gameObject.SetActive(false);
        if (spriteAnimator != null)
        {
            spriteAnimator.SetBool(AnimIsMoving, false);
            spriteAnimator.SetBool(AnimIsDodging, false);
            spriteAnimator.ResetTrigger(AnimAttack);
            if (spriteAnimator.isActiveAndEnabled && spriteAnimator.runtimeAnimatorController != null)
            {
                spriteAnimator.Play("Idle", 0, 0f);
            }
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Palette.SpritePreserve;
            if (idleSprite != null) spriteRenderer.sprite = idleSprite;
        }
    }

    public void PlayPickupPop()
    {
        if (spriteRenderer == null) return;
        if (pickupPopRoutine != null)
        {
            StopCoroutine(pickupPopRoutine);
            spriteRenderer.transform.localScale = new Vector3(
                Mathf.Abs(baselineSpriteScale.x) * FacingDirection,
                baselineSpriteScale.y,
                baselineSpriteScale.z
            );
        }
        pickupPopRoutine = StartCoroutine(PickupPopCoroutine());
    }

    private IEnumerator PickupPopCoroutine()
    {
        Transform t = spriteRenderer.transform;
        yield return Ease.Tween(0.15f, p =>
        {
            float mul = 1f + Mathf.Sin(p * Mathf.PI) * 0.25f;
            t.localScale = new Vector3(
                Mathf.Abs(baselineSpriteScale.x) * FacingDirection * mul,
                baselineSpriteScale.y * mul,
                baselineSpriteScale.z
            );
        }, Ease.OutBack, true);

        t.localScale = new Vector3(
            Mathf.Abs(baselineSpriteScale.x) * FacingDirection,
            baselineSpriteScale.y,
            baselineSpriteScale.z
        );
        pickupPopRoutine = null;
    }

    public void RecalculateStats()
    {
        int endurance = CharacterProgression.Instance != null ? CharacterProgression.Instance.Endurance : 0;
        int armorBonus = equippedArmor != null ? equippedArmor.healthBonus : 0;
        MaxHealth = baseMaxHealth + armorBonus + (endurance * 25);
        if (CurrentHealth > MaxHealth) CurrentHealth = MaxHealth;
    }

    public void ConfigureVisuals(
        SpriteRenderer renderer,
        Sprite idle,
        Sprite run,
        Sprite attack,
        Sprite hurt,
        Transform slashTransform,
        SpriteRenderer slashRenderer,
        LayerMask enemyMask,
        Animator animator = null)
    {
        spriteRenderer = renderer;
        spriteAnimator = animator;
        idleSprite = idle;
        runSprite = run;
        attackSprite = attack;
        hurtSprite = hurt;
        slashEffectTransform = slashTransform;
        slashSpriteRenderer = slashRenderer;
        enemyLayerMask = enemyMask;
        if (spriteRenderer != null) baselineSpriteScale = spriteRenderer.transform.localScale;
    }

    private void Die()
    {
        SoundManager.Instance?.PlaySound("game_over");
        GameManager.Instance?.OnPlayerDied();
    }
}
