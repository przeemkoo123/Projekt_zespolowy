using UnityEngine;

/// <summary>
/// Centralized pooled particle VFX manager. Uses Sprites/Default tinted solely from Palette
/// with zero runtime Instantiate/Destroy per combat or pickup event.
/// </summary>
public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }

    private ParticleSystem hitSystem;
    private ParticleSystem dodgeSystem;
    private ParticleSystem pickupSystem;
    private ParticleSystem levelUpSystem;
    private ParticleSystem slamSystem;
    private ParticleSystem deathSystem;
    private ParticleSystem ambientMotesSystem;

    private Material sharedParticleMat;

    public int ActiveParticleCount
    {
        get
        {
            int count = 0;
            if (hitSystem != null) count += hitSystem.particleCount;
            if (dodgeSystem != null) count += dodgeSystem.particleCount;
            if (pickupSystem != null) count += pickupSystem.particleCount;
            if (levelUpSystem != null) count += levelUpSystem.particleCount;
            if (slamSystem != null) count += slamSystem.particleCount;
            if (deathSystem != null) count += deathSystem.particleCount;
            return count;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        InitializeSystems();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void LateUpdate()
    {
        if (ambientMotesSystem != null && PlayerController.Instance != null)
        {
            Vector3 p = PlayerController.Instance.transform.position;
            ambientMotesSystem.transform.position = new Vector3(p.x, 3.4f, p.z + 2f);
        }
    }

    private void InitializeSystems()
    {
        Shader particleShader = Shader.Find("Sprites/Default");
        sharedParticleMat = new Material(particleShader != null ? particleShader : Shader.Find("Unlit/Transparent"));
        sharedParticleMat.color = Palette.SpritePreserve;

        hitSystem = CreateBurstSystem("VFX_HitBurst", 0.35f, 0.28f, 4.5f, 0.8f);
        dodgeSystem = CreateBurstSystem("VFX_DodgeDust", 0.42f, 0.34f, 2.2f, 0.2f);
        pickupSystem = CreateBurstSystem("VFX_PickupBurst", 0.55f, 0.26f, 3.4f, 0.4f);
        levelUpSystem = CreateBurstSystem("VFX_LevelUpConfetti", 0.95f, 0.34f, 5.8f, 1.2f);
        slamSystem = CreateBurstSystem("VFX_BossSlam", 0.65f, 0.45f, 7.2f, 0.6f);
        deathSystem = CreateBurstSystem("VFX_DeathBurst", 0.65f, 0.38f, 4.2f, 0.3f);
        ambientMotesSystem = CreateAmbientMotesSystem();
    }

    private ParticleSystem CreateBurstSystem(string goName, float lifetime, float size, float speed, float gravity)
    {
        GameObject go = new GameObject(goName);
        go.transform.SetParent(transform, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = lifetime;
        main.startLifetime = lifetime;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        main.startColor = Palette.BoneParchment;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sharedParticleMat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        return ps;
    }

    private ParticleSystem CreateAmbientMotesSystem()
    {
        GameObject go = new GameObject("VFX_AmbientMotes");
        go.transform.SetParent(transform, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.duration = 4f;
        main.startLifetime = 4.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.19f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 24;
        main.startColor = Palette.WithAlpha(Palette.BoneParchment, 0.32f);

        var emission = ps.emission;
        emission.rateOverTime = 5f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(22f, 2.2f, 18f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Palette.BoneParchment, 0f), new GradientColorKey(Palette.EmberGold, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.35f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = g;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sharedParticleMat;
        ps.Play();
        return ps;
    }

    public void PlayHitBurst(Vector3 pos, bool isCrit)
    {
        if (hitSystem == null) return;
        EmitBurst(hitSystem, pos + Vector3.up * 0.9f, isCrit ? 18 : 10, isCrit ? Palette.EmberGold : Palette.CrimsonBright);
    }

    public void PlayDodgeDust(Vector3 pos)
    {
        if (dodgeSystem == null) return;
        EmitBurst(dodgeSystem, pos + Vector3.up * 0.25f, 8, Palette.MutedBone);
    }

    public void PlayPickupBurst(Vector3 pos, Color color)
    {
        if (pickupSystem == null) return;
        EmitBurst(pickupSystem, pos + Vector3.up * 0.75f, 12, color);
    }

    public void PlayLevelUpBurst(Vector3 pos)
    {
        if (levelUpSystem == null) return;
        levelUpSystem.transform.position = pos + Vector3.up * 1.1f;
        var shape = levelUpSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;

        EmitWithPalette(levelUpSystem, 14, Palette.EmberGold);
        EmitWithPalette(levelUpSystem, 12, Palette.BoneParchment);
        EmitWithPalette(levelUpSystem, 10, Palette.ArcaneViolet);
    }

    public void PlayBossSlamBurst(Vector3 pos)
    {
        if (slamSystem == null) return;
        EmitBurst(slamSystem, pos + Vector3.up * 0.4f, 26, Palette.EmberFlame);
    }

    public void PlayDeathBurst(Vector3 pos, bool isBoss)
    {
        if (deathSystem == null) return;
        int count = isBoss ? 42 : 16;
        EmitBurst(deathSystem, pos + Vector3.up * 0.9f, count, isBoss ? Palette.EmberGold : Palette.ArcaneViolet);
    }

    private void EmitBurst(ParticleSystem ps, Vector3 pos, int count, Color color)
    {
        ps.transform.position = pos;
        EmitWithPalette(ps, count, color);
    }

    private void EmitWithPalette(ParticleSystem ps, int count, Color color)
    {
        var emitParams = new ParticleSystem.EmitParams
        {
            startColor = color,
            applyShapeToPosition = true
        };
        ps.Emit(emitParams, count);
    }
}
