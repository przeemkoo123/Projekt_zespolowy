using System;
using UnityEngine;

public enum AttributeType { Strength, Agility, Endurance }

public class CharacterProgression : MonoBehaviour
{
    public static CharacterProgression Instance { get; private set; }

    [SerializeField] private int level = 1;
    [SerializeField] private int currentXP;
    [SerializeField] private int availableAttributePoints;
    [SerializeField] private int strength;
    [SerializeField] private int agility;
    [SerializeField] private int endurance;

    public int Level => level;
    public int CurrentXP => currentXP;
    public int NextLevelXP => GetXPRequiredForLevel(level);
    public int AvailableAttributePoints => availableAttributePoints;
    public int Strength => strength;
    public int Agility => agility;
    public int Endurance => endurance;

    public event Action OnProgressionChanged;
    public event Action<int> OnLevelUp;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public int GetXPRequiredForLevel(int lvl) => Mathf.RoundToInt(90f * Mathf.Pow(lvl, 1.25f) + 10f);

    public void AddXP(int amount, string reason = "")
    {
        currentXP += amount;
        bool leveledUp = false;

        Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
        UIManager.Instance?.SpawnFloatingText(
            playerPos + Vector3.up * 2.5f,
            $"+{amount} XP{(string.IsNullOrEmpty(reason) ? "" : $" ({reason})")}",
            Palette.EmberGold
        );

        while (currentXP >= NextLevelXP)
        {
            currentXP -= NextLevelXP;
            level++;
            availableAttributePoints += 2;
            leveledUp = true;
        }

        if (leveledUp)
        {
            SoundManager.Instance?.PlaySound("level_up");
            PlayerController.Instance?.RecalculateStats();
            PlayerController.Instance?.FullHeal();
            VFXManager.Instance?.PlayLevelUpBurst(playerPos);
            UIManager.Instance?.TriggerLevelUpMilestone(level);
            UIManager.Instance?.SpawnFloatingText(
                playerPos + Vector3.up * 3.2f,
                $"AWANS! POZIOM {level} (+2 PKT)",
                Palette.EmberGold
            );
            OnLevelUp?.Invoke(level);
        }

        OnProgressionChanged?.Invoke();
    }

    public bool AllocatePoint(AttributeType attr)
    {
        if (availableAttributePoints <= 0) return false;
        availableAttributePoints--;

        switch (attr)
        {
            case AttributeType.Strength:
                strength++;
                break;
            case AttributeType.Agility:
                agility++;
                break;
            case AttributeType.Endurance:
                endurance++;
                PlayerController.Instance?.RecalculateStats();
                PlayerController.Instance?.Heal(25f);
                break;
        }

        SoundManager.Instance?.PlaySound("item_pickup");
        OnProgressionChanged?.Invoke();
        return true;
    }

    public void ResetProgression()
    {
        level = 1;
        currentXP = 0;
        availableAttributePoints = 0;
        strength = 0;
        agility = 0;
        endurance = 0;
        OnProgressionChanged?.Invoke();
    }

    public void LoadFromSave(int savedLevel, int savedXP, int savedPoints, int str, int agi, int end)
    {
        level = savedLevel;
        currentXP = savedXP;
        availableAttributePoints = savedPoints;
        strength = str;
        agility = agi;
        endurance = end;
        OnProgressionChanged?.Invoke();
    }
}
