using UnityEngine;

public enum ItemType { Weapon, Armor, Consumable }
public enum ItemRarity { Common, Rare, Epic, Legendary }

[System.Serializable]
public class Item
{
    public string id;
    public string itemName;
    public ItemType type;
    public ItemRarity rarity;
    public int attackPower;
    public int defensePower;
    public int healthBonus;
    public float critBonus;
    public float speedBonus;
    public string description;
}

public class InventoryAndEquipment : MonoBehaviour
{
    public static InventoryAndEquipment Instance { get; private set; }

    public Item starterWeapon = new Item
    {
        id = "starter_sword",
        itemName = "Rdzawe Ostrze",
        type = ItemType.Weapon,
        rarity = ItemRarity.Common,
        attackPower = 12,
        critBonus = 0.05f,
        description = "Wysłużony miecz wędrowca."
    };

    public Item starterArmor = new Item
    {
        id = "starter_armor",
        itemName = "Skórzany Kaftan",
        type = ItemType.Armor,
        rarity = ItemRarity.Common,
        defensePower = 5,
        healthBonus = 30,
        description = "Prosta ochrona przed kłami cienia."
    };

    [SerializeField] private GameObject lootPickupPrefab;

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
        if (PlayerController.Instance != null)
        {
            if (PlayerController.Instance.equippedWeapon == null || string.IsNullOrEmpty(PlayerController.Instance.equippedWeapon.itemName))
            {
                PlayerController.Instance.equippedWeapon = starterWeapon;
            }
            if (PlayerController.Instance.equippedArmor == null || string.IsNullOrEmpty(PlayerController.Instance.equippedArmor.itemName))
            {
                PlayerController.Instance.equippedArmor = starterArmor;
            }
            PlayerController.Instance.RecalculateStats();
            PlayerController.Instance.FullHeal();
        }
    }

    public void SetLootPickupPrefab(GameObject prefab)
    {
        lootPickupPrefab = prefab;
    }

    public void SpawnLootDrop(Vector3 pos, EnemyType enemy)
    {
        Item drop = BuildDropForEnemy(enemy);
        if (lootPickupPrefab != null)
        {
            GameObject obj = Instantiate(lootPickupPrefab, pos + Vector3.up * 0.55f, Quaternion.identity);
            var pickup = obj.GetComponent<LootPickup>();
            if (pickup != null) pickup.SetItem(drop);
        }
        else
        {
            EquipItem(drop);
        }
    }

    private Item BuildDropForEnemy(EnemyType enemy)
    {
        switch (enemy)
        {
            case EnemyType.Boss:
                return new Item
                {
                    id = "obsidian",
                    itemName = "Obsydianowy Pogromca",
                    type = ItemType.Weapon,
                    attackPower = 62,
                    critBonus = 0.20f,
                    rarity = ItemRarity.Legendary
                };
            case EnemyType.Knight:
                return new Item
                {
                    id = "cleaver",
                    itemName = "Zębaty Tasak Rzeźnika",
                    type = ItemType.Weapon,
                    attackPower = 40,
                    critBonus = 0.12f,
                    rarity = ItemRarity.Epic
                };
            case EnemyType.Wraith:
                return new Item
                {
                    id = "void_armor",
                    itemName = "Zbroja z Kości Otchłani",
                    type = ItemType.Armor,
                    defensePower = 20,
                    healthBonus = 75,
                    rarity = ItemRarity.Epic
                };
            case EnemyType.Hound:
                return new Item
                {
                    id = "hound_hide",
                    itemName = "Skóra Ogara Otchłani",
                    type = ItemType.Armor,
                    defensePower = 11,
                    healthBonus = 45,
                    speedBonus = 0.05f,
                    rarity = ItemRarity.Rare
                };
            default:
                return Random.value < 0.5f
                    ? new Item
                    {
                        id = "blood_vial",
                        itemName = "Eliksir Krwi",
                        type = ItemType.Consumable,
                        healthBonus = 38,
                        rarity = ItemRarity.Common
                    }
                    : new Item
                    {
                        id = "bone_sword",
                        itemName = "Miecz z Kości Bestii",
                        type = ItemType.Weapon,
                        attackPower = 22,
                        critBonus = 0.06f,
                        rarity = ItemRarity.Rare
                    };
        }
    }

    public void EquipItem(Item item)
    {
        if (item == null || PlayerController.Instance == null) return;
        SoundManager.Instance?.PlaySound("item_pickup");
        Vector3 popPos = PlayerController.Instance.transform.position + Vector3.up * 2.2f;

        if (item.type == ItemType.Weapon)
        {
            int oldAtk = PlayerController.Instance.equippedWeapon != null ? PlayerController.Instance.equippedWeapon.attackPower : 0;
            if (item.attackPower > oldAtk)
            {
                int diff = item.attackPower - oldAtk;
                PlayerController.Instance.equippedWeapon = item;
                UIManager.Instance?.SpawnFloatingText(popPos, $"ZAŁOŻONO: {item.itemName} (+{diff} ATK)", Palette.ForRarity(item.rarity));
            }
            else
            {
                PlayerController.Instance.Heal(15f);
                CharacterProgression.Instance?.AddXP(25, "Przetopienie broni");
            }
        }
        else if (item.type == ItemType.Armor)
        {
            int oldScore = PlayerController.Instance.equippedArmor != null
                ? PlayerController.Instance.equippedArmor.defensePower * 10 + PlayerController.Instance.equippedArmor.healthBonus
                : 0;
            int newScore = item.defensePower * 10 + item.healthBonus;
            if (newScore > oldScore)
            {
                int diff = item.defensePower - (PlayerController.Instance.equippedArmor != null ? PlayerController.Instance.equippedArmor.defensePower : 0);
                PlayerController.Instance.equippedArmor = item;
                PlayerController.Instance.RecalculateStats();
                PlayerController.Instance.Heal(item.healthBonus * 0.5f);
                UIManager.Instance?.SpawnFloatingText(popPos, $"ZAŁOŻONO: {item.itemName} (+{diff} DEF)", Palette.ForRarity(item.rarity));
            }
            else
            {
                PlayerController.Instance.Heal(20f);
                CharacterProgression.Instance?.AddXP(25, "Przetopienie pancerza");
            }
        }
        else if (item.type == ItemType.Consumable)
        {
            PlayerController.Instance.Heal(item.healthBonus);
            VFXManager.Instance?.PlayPickupBurst(PlayerController.Instance.transform.position, Palette.HealEmerald);
        }
    }
}
