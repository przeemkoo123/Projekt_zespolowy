using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [SerializeField] private string checkpointId = "cp_1";
    [SerializeField] private string checkpointName = "Ognisko Ciernistego Traktu";
    [SerializeField] private GameObject activeFireVisual;
    [SerializeField] private Light fireLight;
    [SerializeField] private SpriteRenderer campfireRenderer;
    [SerializeField] private ParticleSystem fireParticles;

    public bool IsActivated { get; private set; }
    public string CheckpointName => checkpointName;

    private void Start()
    {
        ApplyVisualState();
    }

    private void Update()
    {
        if (IsActivated || PlayerController.Instance == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        Vector3 delta = transform.position - PlayerController.Instance.transform.position;
        delta.y = 0f;
        if (delta.magnitude <= 2.8f)
        {
            UIManager.Instance?.ShowPrompt($"[E] Rozpal: {checkpointName}");
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) ActivateCheckpoint();
        }
    }

    public void ActivateCheckpoint()
    {
        if (IsActivated) return;
        IsActivated = true;
        ApplyVisualState();

        SoundManager.Instance?.PlaySound("checkpoint");
        VFXManager.Instance?.PlayPickupBurst(transform.position + Vector3.up * 0.7f, Palette.EmberGold);
        PlayerController.Instance?.PlayPickupPop();
        PlayerController.Instance?.FullHeal();
        CharacterProgression.Instance?.AddXP(60, "Rozpalenie ogniska");
        GameManager.Instance?.SaveProgress(checkpointId, checkpointName, transform.position + new Vector3(1.4f, 0f, -1.0f));
        UIManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.2f, "ZAPISANO & UZDROWIENIE!", Palette.EmberGold);
    }

    public void Configure(
        string id,
        string displayName,
        GameObject fireVisual,
        Light lightComp,
        SpriteRenderer renderer,
        ParticleSystem particles)
    {
        checkpointId = id;
        checkpointName = displayName;
        activeFireVisual = fireVisual;
        fireLight = lightComp;
        campfireRenderer = renderer;
        fireParticles = particles;
        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        if (activeFireVisual != null) activeFireVisual.SetActive(IsActivated);
        if (fireLight != null) fireLight.enabled = IsActivated;
        if (campfireRenderer != null)
        {
            campfireRenderer.color = IsActivated ? Palette.SpritePreserve : Palette.UnlitEmber;
        }
        if (fireParticles != null)
        {
            if (IsActivated) fireParticles.Play();
            else fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
