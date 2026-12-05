using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Full uGUI + TextMeshPro UI controller for Title, HUD, Boss Bar, Level-Up Milestones,
/// Character Sheet, Pause/Audio Settings, Game Over, Victory, and 0.3s fade transitions.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD Elements")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private UnityEngine.UI.Image healthFillImage;
    [SerializeField] private TMP_Text healthValueText;
    [SerializeField] private UnityEngine.UI.Image staminaFillImage;
    [SerializeField] private UnityEngine.UI.Image xpFillImage;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text pointsHintText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text equipmentText;

    [Header("Boss Bar")]
    [SerializeField] private GameObject bossBarRoot;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private UnityEngine.UI.Image bossHealthFillImage;

    [Header("Prompts & Milestones")]
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject floatingTextPrefab;
    [SerializeField] private UnityEngine.UI.Image screenFlashOverlay;
    [SerializeField] private RectTransform milestoneBannerRect;
    [SerializeField] private TMP_Text milestoneBannerText;

    [Header("Shell Panels")]
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private TMP_Text titlePromptText;
    [SerializeField] private GameObject characterSheetPanel;
    [SerializeField] private TMP_Text characterStatsText;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
    [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text gameOverStatsText;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private TMP_Text victoryStatsText;
    [SerializeField] private UnityEngine.UI.Image fadeOverlay;

    public bool IsCharacterSheetOpen => characterSheetPanel != null && characterSheetPanel.activeSelf;
    public float CurrentXpFill => xpFillImage != null ? xpFillImage.fillAmount : 0f;

    private float targetHealthFill = 1f;
    private float targetStaminaFill = 1f;
    private float targetXpFill;
    private float targetBossFill = 1f;
    private bool promptShownThisFrame;
    private Coroutine fadeRoutine;
    private Coroutine milestoneRoutine;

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
        if (screenFlashOverlay != null)
        {
            screenFlashOverlay.color = Palette.Transparent;
            screenFlashOverlay.gameObject.SetActive(false);
        }
        if (milestoneBannerRect != null) milestoneBannerRect.gameObject.SetActive(false);
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
        if (promptRoot != null) promptRoot.SetActive(false);
        if (fadeOverlay != null)
        {
            fadeOverlay.color = Palette.Transparent;
            fadeOverlay.raycastTarget = false;
        }

        if (SoundManager.Instance != null)
        {
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.MusicVolume);
                musicVolumeSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetMusicVolume(v));
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.SFXVolume);
                sfxVolumeSlider.onValueChanged.AddListener(v => SoundManager.Instance?.SetSFXVolume(v));
            }
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (titlePanel != null && titlePanel.activeSelf && titlePromptText != null)
        {
            float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.9f));
            titlePromptText.color = Palette.WithAlpha(Palette.BoneParchment, pulse);
        }

        UpdateHudValues();
        AnimateBars(dt);

        if (IsCharacterSheetOpen)
        {
            RefreshCharacterSheetText();
        }
    }

    private void LateUpdate()
    {
        if (promptRoot != null)
        {
            if (!promptShownThisFrame && promptRoot.activeSelf)
            {
                promptRoot.SetActive(false);
            }
            promptShownThisFrame = false;
        }
    }

    private void UpdateHudValues()
    {
        if (PlayerController.Instance != null)
        {
            float hp = PlayerController.Instance.CurrentHealth;
            float maxHp = Mathf.Max(1f, PlayerController.Instance.MaxHealth);
            targetHealthFill = Mathf.Clamp01(hp / maxHp);
            if (healthValueText != null)
            {
                healthValueText.text = $"HP  {Mathf.CeilToInt(hp)} / {Mathf.RoundToInt(maxHp)}";
            }

            float stam = PlayerController.Instance.CurrentStamina;
            float maxStam = Mathf.Max(1f, PlayerController.Instance.MaxStamina);
            targetStaminaFill = Mathf.Clamp01(stam / maxStam);

            if (equipmentText != null)
            {
                string weapon = PlayerController.Instance.equippedWeapon != null ? PlayerController.Instance.equippedWeapon.itemName : "-";
                int atk = PlayerController.Instance.CalculateAttackDamage(false);
                string armor = PlayerController.Instance.equippedArmor != null ? PlayerController.Instance.equippedArmor.itemName : "-";
                int def = PlayerController.Instance.TotalDefense;
                equipmentText.text = $"Broń: {weapon} ({atk} ATK)\nZbroja: {armor} ({def} DEF)";
            }
        }

        if (CharacterProgression.Instance != null)
        {
            int curXp = CharacterProgression.Instance.CurrentXP;
            int nextXp = Mathf.Max(1, CharacterProgression.Instance.NextLevelXP);
            targetXpFill = Mathf.Clamp01((float)curXp / nextXp);
            if (levelText != null)
            {
                levelText.text = $"POZ. {CharacterProgression.Instance.Level}  •  {curXp}/{nextXp} XP";
            }
            if (pointsHintText != null)
            {
                int pts = CharacterProgression.Instance.AvailableAttributePoints;
                pointsHintText.gameObject.SetActive(pts > 0);
                if (pts > 0) pointsHintText.text = $"[C] +{pts} PKT!";
            }
        }

        if (GameManager.Instance != null && objectiveText != null)
        {
            objectiveText.text =
                $"CEL: Pokonaj Malakora (Północ)\n" +
                $"Wrogowie: {GameManager.Instance.EnemiesDefeatedCount}   " +
                $"Skrzynie: {GameManager.Instance.ChestsOpenedCount}/{Mathf.Max(1, GameManager.Instance.TotalChestsInWorld)}   " +
                $"Ogniska: {GameManager.Instance.CheckpointsLitCount}/{Mathf.Max(1, GameManager.Instance.TotalCheckpointsInWorld)}";
        }
    }

    private void AnimateBars(float dt)
    {
        float step = dt * 3.5f;
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = Mathf.MoveTowards(healthFillImage.fillAmount, targetHealthFill, step);
        }
        if (staminaFillImage != null)
        {
            staminaFillImage.fillAmount = Mathf.MoveTowards(staminaFillImage.fillAmount, targetStaminaFill, step * 1.4f);
        }
        if (xpFillImage != null)
        {
            xpFillImage.fillAmount = Mathf.MoveTowards(xpFillImage.fillAmount, targetXpFill, step);
        }
        if (bossHealthFillImage != null && bossBarRoot != null && bossBarRoot.activeSelf)
        {
            bossHealthFillImage.fillAmount = Mathf.MoveTowards(bossHealthFillImage.fillAmount, targetBossFill, step);
        }
    }

    public void ShowTitleScreen(bool show)
    {
        if (titlePanel != null) titlePanel.SetActive(show);
        if (hudRoot != null) hudRoot.SetActive(!show);
        if (show)
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (characterSheetPanel != null) characterSheetPanel.SetActive(false);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
        }
    }

    public void TransitionWithFade(Action midpointAction)
    {
        if (fadeOverlay == null)
        {
            midpointAction?.Invoke();
            return;
        }
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(midpointAction));
    }

    private IEnumerator FadeRoutine(Action midpointAction)
    {
        fadeOverlay.gameObject.SetActive(true);
        yield return Ease.Tween(0.15f, t =>
        {
            fadeOverlay.color = Palette.WithAlpha(Palette.VoidInk, t);
        }, Ease.OutCubic, true);

        midpointAction?.Invoke();

        yield return Ease.Tween(0.18f, t =>
        {
            fadeOverlay.color = Palette.WithAlpha(Palette.VoidInk, 1f - t);
        }, Ease.OutCubic, true);

        fadeOverlay.color = Palette.Transparent;
        fadeRoutine = null;
    }

    public void ToggleCharacterSheet()
    {
        if (characterSheetPanel == null) return;
        bool open = !characterSheetPanel.activeSelf;
        characterSheetPanel.SetActive(open);
        SoundManager.Instance?.PlaySound("ui_click");
        if (open) RefreshCharacterSheetText();
    }

    public void CloseCharacterSheet()
    {
        if (characterSheetPanel != null) characterSheetPanel.SetActive(false);
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
        {
            Time.timeScale = 1f;
        }
    }

    public void AllocateAttributeFromUI(int attributeIndex)
    {
        if (CharacterProgression.Instance == null) return;
        CharacterProgression.Instance.AllocatePoint((AttributeType)attributeIndex);
        RefreshCharacterSheetText();
    }

    private void RefreshCharacterSheetText()
    {
        if (characterStatsText == null || CharacterProgression.Instance == null || PlayerController.Instance == null) return;
        var cp = CharacterProgression.Instance;
        var p = PlayerController.Instance;
        string wName = p.equippedWeapon != null ? p.equippedWeapon.itemName : "Brak";
        string aName = p.equippedArmor != null ? p.equippedArmor.itemName : "Brak";

        characterStatsText.text =
            $"Poziom: {cp.Level}   (XP: {cp.CurrentXP} / {cp.NextLevelXP})\n" +
            $"Wolne punkty: {cp.AvailableAttributePoints}\n\n" +
            $"Siła (STR): {cp.Strength}   |   Atak: {p.CalculateAttackDamage(false)} (Crit: {p.CalculateAttackDamage(true)})\n" +
            $"Zwinność (AGI): {cp.Agility}   |   Prędkość: {p.EffectiveMoveSpeed:F1} m/s\n" +
            $"Wytrzymałość (END): {cp.Endurance}   |   HP: {Mathf.CeilToInt(p.CurrentHealth)}/{Mathf.RoundToInt(p.MaxHealth)}   |   Obrona: {p.TotalDefense}\n\n" +
            $"Wyposażona broń: {wName}\n" +
            $"Wyposażona zbroja: {aName}";
    }

    public void UpdateBossHealth(string bossTitle, int hp, int maxHp, int phase)
    {
        if (bossBarRoot != null && !bossBarRoot.activeSelf) bossBarRoot.SetActive(true);
        string roman = phase == 3 ? "III" : (phase == 2 ? "II" : "I");
        if (bossNameText != null) bossNameText.text = $"{bossTitle}  —  FAZA {roman}  ({hp}/{maxHp})";
        targetBossFill = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
    }

    public void HideBossHealth()
    {
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
    }

    public void ShowPrompt(string txt)
    {
        if (promptRoot == null || promptText == null) return;
        promptShownThisFrame = true;
        if (!promptRoot.activeSelf) promptRoot.SetActive(true);
        promptText.text = txt;
    }

    public void SpawnFloatingText(Vector3 pos, string txt, Color col)
    {
        if (floatingTextPrefab == null) return;
        GameObject ft = Instantiate(floatingTextPrefab, pos, Quaternion.identity);
        var behaviour = ft.GetComponent<FloatingTextBehaviour>();
        if (behaviour != null)
        {
            behaviour.Initialize(txt, col);
        }
        else
        {
            var tmp = ft.GetComponentInChildren<TMP_Text>();
            if (tmp != null) { tmp.text = txt; tmp.color = col; }
            Destroy(ft, 1.0f);
        }
    }

    public void TriggerLevelUpMilestone(int newLevel)
    {
        if (milestoneRoutine != null) StopCoroutine(milestoneRoutine);
        milestoneRoutine = StartCoroutine(LevelUpMilestoneCoroutine(newLevel));
    }

    private IEnumerator LevelUpMilestoneCoroutine(int newLevel)
    {
        Coroutine flashJob = null;
        if (screenFlashOverlay != null)
        {
            screenFlashOverlay.gameObject.SetActive(true);
            flashJob = StartCoroutine(FlashCoroutine());
        }

        if (milestoneBannerRect != null)
        {
            milestoneBannerRect.gameObject.SetActive(true);
            if (milestoneBannerText != null)
            {
                milestoneBannerText.text = $"AWANS! POZIOM {newLevel}\n(+2 PUNKTY ROZWOJU [C])";
            }
            yield return Ease.Tween(0.35f, t =>
            {
                milestoneBannerRect.localScale = Vector3.one * Mathf.Max(0.01f, t);
            }, Ease.OutBack, true);

            yield return new WaitForSecondsRealtime(1.3f);

            yield return Ease.Tween(0.20f, t =>
            {
                milestoneBannerRect.localScale = Vector3.one * Mathf.Max(0.01f, 1f - t);
            }, Ease.OutCubic, true);

            milestoneBannerRect.gameObject.SetActive(false);
        }
        else if (flashJob != null)
        {
            yield return flashJob;
        }
        milestoneRoutine = null;
    }

    private IEnumerator FlashCoroutine()
    {
        yield return Ease.Tween(0.14f, t =>
        {
            screenFlashOverlay.color = Palette.WithAlpha(Palette.EmberGold, Mathf.Lerp(0.42f, 0f, t));
        }, Ease.OutCubic, true);
        screenFlashOverlay.gameObject.SetActive(false);
    }

    public void ShowPauseMenu(bool show)
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(show);
        if (show && SoundManager.Instance != null)
        {
            if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.MusicVolume);
            if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.SFXVolume);
        }
    }

    public void ShowGameOverMenu(bool show)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(show);
        if (hudRoot != null) hudRoot.SetActive(!show);
        if (show && gameOverStatsText != null)
        {
            gameOverStatsText.text = BuildRunSummaryText();
        }
    }

    public void ShowVictoryMenu(bool show)
    {
        if (victoryPanel != null) victoryPanel.SetActive(show);
        if (hudRoot != null) hudRoot.SetActive(!show);
        if (show && victoryStatsText != null)
        {
            victoryStatsText.text = BuildRunSummaryText();
        }
    }

    private string BuildRunSummaryText()
    {
        float playSeconds = GameManager.Instance != null ? GameManager.Instance.PlayTime : 0f;
        int mins = Mathf.FloorToInt(playSeconds / 60f);
        int secs = Mathf.FloorToInt(playSeconds % 60f);
        int lvl = CharacterProgression.Instance != null ? CharacterProgression.Instance.Level : 1;
        int kills = GameManager.Instance != null ? GameManager.Instance.EnemiesDefeatedCount : 0;
        int chests = GameManager.Instance != null ? GameManager.Instance.ChestsOpenedCount : 0;
        int totalChests = GameManager.Instance != null ? GameManager.Instance.TotalChestsInWorld : 3;
        string weapon = PlayerController.Instance != null && PlayerController.Instance.equippedWeapon != null
            ? PlayerController.Instance.equippedWeapon.itemName : "-";

        return $"Czas gry: {mins:00}:{secs:00}   |   Poziom: {lvl}\n" +
               $"Pokonani wrogowie: {kills}   |   Skrzynie: {chests}/{totalChests}\n" +
               $"Ostateczna broń: {weapon}";
    }

    public void ConfigureReferences(
        GameObject hud,
        UnityEngine.UI.Image hpFill,
        TMP_Text hpText,
        UnityEngine.UI.Image stamFill,
        UnityEngine.UI.Image xpFill,
        TMP_Text lvlText,
        TMP_Text ptsHint,
        TMP_Text objText,
        TMP_Text eqText,
        GameObject bossRoot,
        TMP_Text bossTitle,
        UnityEngine.UI.Image bossFill,
        GameObject prmRoot,
        TMP_Text prmText,
        GameObject ftPrefab,
        UnityEngine.UI.Image flashImg,
        RectTransform bannerRect,
        TMP_Text bannerText,
        GameObject titlePnl,
        TMP_Text titlePrmText,
        GameObject charPanel,
        TMP_Text charStats,
        GameObject pausePanel,
        UnityEngine.UI.Slider musSlider,
        UnityEngine.UI.Slider sfxSlid,
        GameObject goPanel,
        TMP_Text goStats,
        GameObject vicPanel,
        TMP_Text vicStats,
        UnityEngine.UI.Image fadeImg)
    {
        hudRoot = hud;
        healthFillImage = hpFill;
        healthValueText = hpText;
        staminaFillImage = stamFill;
        xpFillImage = xpFill;
        levelText = lvlText;
        pointsHintText = ptsHint;
        objectiveText = objText;
        equipmentText = eqText;
        bossBarRoot = bossRoot;
        bossNameText = bossTitle;
        bossHealthFillImage = bossFill;
        promptRoot = prmRoot;
        promptText = prmText;
        floatingTextPrefab = ftPrefab;
        screenFlashOverlay = flashImg;
        milestoneBannerRect = bannerRect;
        milestoneBannerText = bannerText;
        titlePanel = titlePnl;
        titlePromptText = titlePrmText;
        characterSheetPanel = charPanel;
        characterStatsText = charStats;
        pauseMenuPanel = pausePanel;
        musicVolumeSlider = musSlider;
        sfxVolumeSlider = sfxSlid;
        gameOverPanel = goPanel;
        gameOverStatsText = goStats;
        victoryPanel = vicPanel;
        victoryStatsText = vicStats;
        fadeOverlay = fadeImg;
    }
}
