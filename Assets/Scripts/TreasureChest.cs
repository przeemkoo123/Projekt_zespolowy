using System.Collections;
using UnityEngine;

public class TreasureChest : MonoBehaviour
{
    [SerializeField] private Item[] chestItems;
    [SerializeField] private GameObject openVisual;
    [SerializeField] private GameObject closedVisual;
    [SerializeField] private SpriteRenderer chestRenderer;
    [SerializeField] private Light chestLight;
    [SerializeField] private ParticleSystem shimmerParticles;

    public bool IsOpened { get; private set; }

    private void Start()
    {
        ApplyVisualState();
    }

    private void Update()
    {
        if (IsOpened || PlayerController.Instance == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        Vector3 delta = transform.position - PlayerController.Instance.transform.position;
        delta.y = 0f;
        if (delta.magnitude <= 2.6f)
        {
            UIManager.Instance?.ShowPrompt("[E] Otwórz skrzynię ze skarbem");
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) OpenChest();
        }
    }

    public void OpenChest()
    {
        if (IsOpened) return;
        IsOpened = true;
        ApplyVisualState();

        SoundManager.Instance?.PlaySound("chest_open");
        CameraFollow.Instance?.TriggerShake(0.22f);
        VFXManager.Instance?.PlayPickupBurst(transform.position + Vector3.up * 0.7f, Palette.EmberGold);
        PlayerController.Instance?.PlayPickupPop();
        StartCoroutine(OpenPopCoroutine());

        GameManager.Instance?.OnChestOpened();
        CharacterProgression.Instance?.AddXP(45, "Otwarcie skrzyni");
        if (chestItems != null)
        {
            foreach (var itm in chestItems)
            {
                InventoryAndEquipment.Instance?.EquipItem(itm);
            }
        }
    }

    public void Configure(
        Item[] items,
        SpriteRenderer renderer,
        Light lightComp,
        ParticleSystem particles,
        GameObject closedObj = null,
        GameObject openObj = null)
    {
        chestItems = items;
        chestRenderer = renderer;
        chestLight = lightComp;
        shimmerParticles = particles;
        closedVisual = closedObj;
        openVisual = openObj;
        ApplyVisualState();
    }

    private IEnumerator OpenPopCoroutine()
    {
        if (chestRenderer == null) yield break;
        Transform t = chestRenderer.transform;
        Vector3 baseScale = t.localScale;
        yield return Ease.Tween(0.18f, p =>
        {
            float mul = 1f + Mathf.Sin(p * Mathf.PI) * 0.22f;
            t.localScale = baseScale * mul;
        }, Ease.OutBack, false);
        t.localScale = baseScale;
    }

    private void ApplyVisualState()
    {
        if (openVisual != null) openVisual.SetActive(IsOpened);
        if (closedVisual != null) closedVisual.SetActive(!IsOpened);
        if (chestRenderer != null)
        {
            chestRenderer.color = IsOpened ? Palette.OpenedWood : Palette.SpritePreserve;
        }
        if (chestLight != null) chestLight.enabled = !IsOpened;
        if (shimmerParticles != null)
        {
            if (IsOpened) shimmerParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else shimmerParticles.Play();
        }
    }
}
