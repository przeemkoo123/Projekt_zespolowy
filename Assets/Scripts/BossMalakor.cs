using System.Collections.Generic;
using UnityEngine;

public class BossMalakor : EnemyAI
{
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite windupSprite;
    [SerializeField] private Sprite slashSprite;
    [SerializeField] private Sprite slamSprite;
    [SerializeField] private Sprite hurtSprite;
    [SerializeField] private GameObject shockwavePrefab;
    [SerializeField] private GameObject minionPrefab;

    private int currentPhase = 1;
    private float specialAttackTimer = 4.2f;
    private float animTimer;
    private bool isEncounterActive;
    private readonly List<GameObject> spawnedMinions = new List<GameObject>();

    protected override void Start()
    {
        enemyType = EnemyType.Boss;
        enemyName = "MALAKOR - WŁADCA CIENIA";
        maxHealth = 950;
        attackPower = 38;
        moveSpeed = 3.1f;
        attackRange = 3.6f;
        attackCooldown = 2.1f;
        windupDuration = 0.65f;
        xpReward = 500;
        aggroRange = 17f;
        base.Start();
        SetSprite(idleSprite);
    }

    public override void ResetEnemy()
    {
        base.ResetEnemy();
        currentPhase = 1;
        isEncounterActive = false;
        specialAttackTimer = 4.2f;
        animTimer = 0f;
        ClearMinions();
        SetSprite(idleSprite);
        UIManager.Instance?.HideBossHealth();
    }

    private void LateUpdate()
    {
        if (IsDead || (GameManager.Instance != null && GameManager.Instance.IsGamePaused)) return;

        Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        if (!isEncounterActive && player != null)
        {
            Vector3 delta = player.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude <= aggroRange)
            {
                ActivateEncounter();
            }
        }

        if (!isEncounterActive) return;

        if (State == EnemyState.Windup && animTimer <= 0f)
        {
            SetSprite(windupSprite != null ? windupSprite : idleSprite);
        }
        else if (animTimer > 0f)
        {
            animTimer -= Time.deltaTime;
            if (animTimer <= 0f && State != EnemyState.Windup) SetSprite(idleSprite);
        }

        float ratio = maxHealth > 0 ? (float)CurrentHealth / maxHealth : 0f;
        int nextPhase = ratio < 0.33f ? 3 : (ratio < 0.66f ? 2 : 1);
        if (nextPhase > currentPhase)
        {
            currentPhase = nextPhase;
            SoundManager.Instance?.PlaySound("boss_roar");
            UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 3.4f, $"FAZA {currentPhase}!", Palette.EmberFlame);
        }
        else
        {
            currentPhase = nextPhase;
        }

        UIManager.Instance?.UpdateBossHealth(enemyName, CurrentHealth, maxHealth, currentPhase);

        specialAttackTimer -= Time.deltaTime;
        if (specialAttackTimer <= 0f)
        {
            specialAttackTimer = currentPhase == 3 ? 3.2f : 4.6f;
            SoundManager.Instance?.PlaySound("boss_roar");

            if (currentPhase >= 2)
            {
                SoundManager.Instance?.PlaySound("boss_slam");
                SetSprite(slamSprite);
                animTimer = 0.55f;
                CameraFollow.Instance?.TriggerShake(0.6f);
                VFXManager.Instance?.PlayBossSlamBurst(transform.position);
                if (shockwavePrefab != null) Instantiate(shockwavePrefab, transform.position, Quaternion.identity);
            }

            if (currentPhase == 3 && minionPrefab != null)
            {
                CleanupDeadMinions();
                if (spawnedMinions.Count < 3)
                {
                    Vector3 spawnPos = transform.position + new Vector3(Random.Range(-3f, 3f), 0f, -2.5f);
                    GameObject minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
                    spawnedMinions.Add(minion);
                }
            }
        }
    }

    private void ActivateEncounter()
    {
        if (isEncounterActive) return;
        isEncounterActive = true;
        SoundManager.Instance?.PlaySound("boss_roar");
        CameraFollow.Instance?.TriggerShake(0.45f);
        UIManager.Instance?.UpdateBossHealth(enemyName, CurrentHealth, maxHealth, currentPhase);
    }

    protected override void ExecuteAttack()
    {
        SetSprite(slashSprite);
        animTimer = 0.35f;
        base.ExecuteAttack();
    }

    public override void TakeDamage(int damage, bool isCrit, Vector3 hitDirection)
    {
        if (!isEncounterActive) ActivateEncounter();
        base.TakeDamage(damage, isCrit, hitDirection);
        if (!IsDead)
        {
            SetSprite(hurtSprite);
            animTimer = 0.25f;
            UIManager.Instance?.UpdateBossHealth(enemyName, CurrentHealth, maxHealth, currentPhase);
        }
    }

    protected override void Die()
    {
        ClearMinions();
        UIManager.Instance?.HideBossHealth();
        SoundManager.Instance?.PlaySound("victory");
        base.Die();
        GameManager.Instance?.OnVictory();
    }

    public void ConfigureBossAssets(
        Sprite idle,
        Sprite windup,
        Sprite slash,
        Sprite slam,
        Sprite hurt,
        GameObject shockwave,
        GameObject minion)
    {
        idleSprite = idle;
        windupSprite = windup;
        slashSprite = slash;
        slamSprite = slam;
        hurtSprite = hurt;
        shockwavePrefab = shockwave;
        minionPrefab = minion;
    }

    private void CleanupDeadMinions()
    {
        for (int i = spawnedMinions.Count - 1; i >= 0; i--)
        {
            if (spawnedMinions[i] == null || !spawnedMinions[i].activeInHierarchy)
            {
                if (spawnedMinions[i] != null) Destroy(spawnedMinions[i]);
                spawnedMinions.RemoveAt(i);
            }
        }
    }

    private void ClearMinions()
    {
        for (int i = 0; i < spawnedMinions.Count; i++)
        {
            if (spawnedMinions[i] != null) Destroy(spawnedMinions[i]);
        }
        spawnedMinions.Clear();
    }

    private void SetSprite(Sprite s)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null && s != null) spriteRenderer.sprite = s;
    }
}
