using UnityEngine;

public class LootPickup : MonoBehaviour
{
    [SerializeField] private Item item;
    [SerializeField] private SpriteRenderer orbRenderer;
    [SerializeField] private SpriteRenderer ringRenderer;
    [SerializeField] private Light rarityLight;

    private Vector3 basePos;
    private float seed;

    private void Awake()
    {
        basePos = transform.position;
        seed = Random.Range(0f, 6.28f);
        if (orbRenderer == null) orbRenderer = GetComponentInChildren<SpriteRenderer>();
        if (rarityLight == null) rarityLight = GetComponentInChildren<Light>();
        ApplyRarityColors();
    }

    public void SetItem(Item itm)
    {
        item = itm;
        basePos = transform.position;
        ApplyRarityColors();
    }

    public void ConfigureVisuals(SpriteRenderer orb, SpriteRenderer ring, Light glowLight)
    {
        orbRenderer = orb;
        ringRenderer = ring;
        rarityLight = glowLight;
        ApplyRarityColors();
    }

    private void ApplyRarityColors()
    {
        Color rarityCol = item != null ? Palette.ForRarity(item.rarity) : Palette.EmberGold;
        if (orbRenderer != null) orbRenderer.color = rarityCol;
        if (ringRenderer != null) ringRenderer.color = Palette.WithAlpha(rarityCol, 0.7f);
        if (rarityLight != null) rarityLight.color = rarityCol;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        float bob = Mathf.Sin(Time.time * 3.2f + seed) * 0.14f;
        transform.position = new Vector3(basePos.x, basePos.y + bob, basePos.z);
        if (orbRenderer != null) orbRenderer.transform.Rotate(0f, 65f * Time.deltaTime, 0f);

        if (PlayerController.Instance != null)
        {
            Vector3 delta = transform.position - PlayerController.Instance.transform.position;
            delta.y = 0f;
            if (delta.magnitude <= 2.3f)
            {
                string summary = GetStatSummary();
                UIManager.Instance?.ShowPrompt($"[E] Podnieś: {item?.itemName}{summary}");
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
                {
                    Collect();
                }
            }
        }
    }

    public void Collect()
    {
        Color col = item != null ? Palette.ForRarity(item.rarity) : Palette.EmberGold;
        VFXManager.Instance?.PlayPickupBurst(transform.position, col);
        PlayerController.Instance?.PlayPickupPop();
        InventoryAndEquipment.Instance?.EquipItem(item);
        GameManager.Instance?.OnLootCollected();
        Destroy(gameObject);
    }

    private string GetStatSummary()
    {
        if (item == null) return "";
        if (item.type == ItemType.Weapon) return $" (+{item.attackPower} ATK)";
        if (item.type == ItemType.Armor) return $" (+{item.defensePower} DEF, +{item.healthBonus} HP)";
        return $" (+{item.healthBonus} HP)";
    }
}
