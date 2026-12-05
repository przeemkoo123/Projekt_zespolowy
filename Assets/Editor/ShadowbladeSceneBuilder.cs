using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds and wires the complete playable Shadowblade 2.5D gothic action-RPG scene,
/// configuring all texture importers, materials, prefabs, world zones, enemies,
/// Boss Malakor, checkpoints, treasure chests, and styled uGUI/TMP shell & HUD.
/// </summary>
public static class ShadowbladeSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainScene.unity";
    private const string MaterialsDir = "Assets/Materials";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string ScenesDir = "Assets/Scenes";
    private const string AnimationsDir = "Assets/Animations";

    private sealed class BuiltAssets
    {
        public Sprite uiSolid;
        public Sprite ringSoft;
        public Sprite orbSoft;

        public Material matSpriteCutout;
        public Material matGround;
        public Material matPathStone;
        public Material matSlashArc;
        public Material matTelegraph;
        public Material matShockwave;
        public Material matParticleSoft;
        public TMP_FontAsset uiFont;

        public Sprite playerIdle;
        public Sprite playerRun;
        public Sprite playerAttack;
        public Sprite playerHurt;
        public Sprite[] knightRunFrames;
        public Sprite[] knightChopFrames;
        public RuntimeAnimatorController playerAnimatorController;
        public Sprite slashArc;

        public Sprite bossIdle;
        public Sprite bossWindup;
        public Sprite bossSlash;
        public Sprite bossSlam;
        public Sprite bossHurt;

        public Sprite spider;
        public Sprite hound;
        public Sprite knight;
        public Sprite wraith;

        public Sprite tree;
        public Sprite[] tree1Variants;
        public Sprite[] tree2Variants;
        public Sprite bush;
        public Sprite gravestone;
        public Sprite campfire;
        public Sprite chest;

        public GameObject lootPickupPrefab;
        public GameObject floatingTextPrefab;
        public GameObject shockwavePrefab;
        public GameObject minionPrefab;
    }

    [MenuItem("Shadowblade/Build Complete Scene")]
    public static void BuildCompleteGame()
    {
        EnsureDirectories();
        EnsureTmpEssentials();
        EnsureUtilityTextures();
        ConfigureAllTextureImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        BuiltAssets assets = LoadAndCreateAssets();
        CreatePrefabs(assets);
        BuildMainScene(assets);

        AssetDatabase.SaveAssets();
        Debug.Log("[ShadowbladeSceneBuilder] Complete game scene built and saved to " + ScenePath);
    }

    private static void EnsureDirectories()
    {
        string[] dirs = { MaterialsDir, PrefabsDir, ScenesDir, AnimationsDir };
        foreach (string d in dirs)
        {
            if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        }
    }

    private static void EnsureTmpEssentials()
    {
        if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
        {
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }
    }

    private static void EnsureUtilityTextures()
    {
        CreateSolidWhitePng($"{MaterialsDir}/UI_Solid.png", 8);
        CreateRingPng($"{MaterialsDir}/Ring_Soft.png", 128);
        CreateOrbPng($"{MaterialsDir}/Orb_Soft.png", 64);
    }

    private static void CreateSolidWhitePng(string path, int size)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void CreateRingPng(string path, int size)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.08f, 2f));
                float innerFill = r < 0.84f ? 0.16f * Mathf.Clamp01(r / 0.84f) : 0f;
                float alpha = Mathf.Clamp01(outerRing + innerFill);
                if (r > 0.98f) alpha = 0f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void CreateOrbPng(string path, int size)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - r);
                alpha = alpha * alpha * (3f - 2f * alpha);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureAllTextureImporters()
    {
        ConfigureGroundTexture("Assets/Textures/ground.png");

        var spritePivots = new Dictionary<string, Vector2>
        {
            { "Assets/Textures/player_idle.png", new Vector2(0.5f, 0.11f) },
            { "Assets/Textures/player_run.png", new Vector2(0.5f, 0.11f) },
            { "Assets/Textures/player_attack.png", new Vector2(0.5f, 0.11f) },
            { "Assets/Textures/player_hurt.png", new Vector2(0.5f, 0.11f) },

            { "Assets/Textures/boss_idle.png", new Vector2(0.5f, 0.06f) },
            { "Assets/Textures/boss_windup.png", new Vector2(0.5f, 0.06f) },
            { "Assets/Textures/boss_slash.png", new Vector2(0.5f, 0.06f) },
            { "Assets/Textures/boss_slam.png", new Vector2(0.5f, 0.06f) },
            { "Assets/Textures/boss_hurt.png", new Vector2(0.5f, 0.06f) },

            { "Assets/Textures/spider.png", new Vector2(0.5f, 0.10f) },
            { "Assets/Textures/hound.png", new Vector2(0.5f, 0.15f) },
            { "Assets/Textures/knight.png", new Vector2(0.5f, 0.145f) },
            { "Assets/Textures/wraith.png", new Vector2(0.5f, 0.15f) },

            { "Assets/Textures/tree.png", new Vector2(0.5f, 0.06f) },
            { "Assets/Textures/bush.png", new Vector2(0.5f, 0.13f) },
            { "Assets/Textures/gravestone.png", new Vector2(0.5f, 0.12f) },
            { "Assets/Textures/campfire.png", new Vector2(0.5f, 0.11f) },
            { "Assets/Textures/chest.png", new Vector2(0.5f, 0.24f) },
            { "Assets/Textures/slash_arc.png", new Vector2(0.5f, 0.50f) },

            { $"{MaterialsDir}/UI_Solid.png", new Vector2(0.5f, 0.5f) },
            { $"{MaterialsDir}/Ring_Soft.png", new Vector2(0.5f, 0.5f) },
            { $"{MaterialsDir}/Orb_Soft.png", new Vector2(0.5f, 0.5f) },
        };

        foreach (var kvp in spritePivots)
        {
            ConfigureSpriteTexture(kvp.Key, kvp.Value);
        }

        ConfigureKnightSpriteSheets();
        ConfigureTreeSpriteSheets();
    }

    private static void ConfigureKnightSpriteSheets()
    {
        ConfigureSpriteSheet(
            "Assets/Textures/knight_run_sheet.png",
            5,
            5,
            25,
            21.4f,
            new Vector2(66f / 128f, 31f / 128f),
            "knight_run"
        );

        ConfigureSpriteSheet(
            "Assets/Textures/knight_axe_chop_sheet.png",
            5,
            5,
            22,
            12.1f,
            new Vector2(63f / 128f, 15f / 128f),
            "knight_chop"
        );
    }

    private static void ConfigureTreeSpriteSheets()
    {
        Vector2[] tree1Pivots =
        {
            new Vector2(0.496f, 0.000f), new Vector2(0.484f, 0.016f), new Vector2(0.504f, 0.008f), new Vector2(0.516f, 0.008f),
            new Vector2(0.504f, 0.008f), new Vector2(0.492f, 0.000f), new Vector2(0.484f, 0.000f), new Vector2(0.473f, 0.016f),
            new Vector2(0.520f, 0.039f), new Vector2(0.496f, 0.000f), new Vector2(0.500f, 0.000f), new Vector2(0.543f, 0.016f),
            new Vector2(0.500f, 0.016f), new Vector2(0.492f, 0.023f), new Vector2(0.492f, 0.008f)
        };

        Vector2[] tree2Pivots =
        {
            new Vector2(0.496f, 0.000f), new Vector2(0.484f, 0.016f), new Vector2(0.504f, 0.008f), new Vector2(0.516f, 0.008f),
            new Vector2(0.504f, 0.008f), new Vector2(0.492f, 0.000f), new Vector2(0.484f, 0.000f), new Vector2(0.473f, 0.016f),
            new Vector2(0.520f, 0.039f), new Vector2(0.496f, 0.000f), new Vector2(0.500f, 0.000f), new Vector2(0.473f, 0.016f),
            new Vector2(0.500f, 0.016f), new Vector2(0.492f, 0.023f), new Vector2(0.492f, 0.008f)
        };

        ConfigureSpriteSheet(
            "Assets/Textures/tree1.png",
            4,
            4,
            15,
            30f,
            new Vector2(0.5f, 0.01f),
            "tree1",
            tree1Pivots
        );

        ConfigureSpriteSheet(
            "Assets/Textures/tree2.png",
            4,
            4,
            15,
            30f,
            new Vector2(0.5f, 0.01f),
            "tree2",
            tree2Pivots
        );
    }

    private static void ConfigureSpriteSheet(
        string assetPath,
        int cols,
        int rows,
        int frameCount,
        float pixelsToUnits,
        Vector2 pivot,
        string namePrefix,
        Vector2[] perCellPivots = null)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) throw new InvalidOperationException($"Missing TextureImporter at {assetPath}");

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsToUnits = pixelsToUnits;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.wrapMode = TextureWrapMode.Clamp;

        TextureImporterSettings settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (dataProvider == null)
        {
            throw new InvalidOperationException($"SpriteDataProvider unavailable for {assetPath}");
        }
        dataProvider.InitSpriteEditorDataProvider();

        ISpriteFrameEditCapability editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null)
        {
            throw new InvalidOperationException($"Edit capability not supported by importer for {assetPath}");
        }
        var capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !capability.HasCapability(EEditCapability.EditSpriteRect) ||
            !capability.HasCapability(EEditCapability.EditSpriteName) ||
            !capability.HasCapability(EEditCapability.EditPivot))
        {
            throw new InvalidOperationException($"Required sprite slicing capabilities missing for {assetPath}");
        }

        int texW = 640;
        int texH = 640;
        ITextureDataProvider texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
        if (texProvider != null)
        {
            texProvider.GetTextureActualWidthAndHeight(out texW, out texH);
        }

        int cellW = texW / cols;
        int cellH = texH / rows;

        var existingByName = new Dictionary<string, GUID>(StringComparer.Ordinal);
        SpriteRect[] existing = dataProvider.GetSpriteRects();
        if (existing != null)
        {
            foreach (SpriteRect r in existing)
            {
                if (!string.IsNullOrEmpty(r.name)) existingByName[r.name] = r.spriteID;
            }
        }

        SpriteRect[] rects = new SpriteRect[frameCount];
        var pairs = new List<SpriteNameFileIdPair>(frameCount);
        for (int i = 0; i < frameCount; i++)
        {
            int r = i / cols;
            int c = i % cols;
            float rectX = c * cellW;
            float rectY = texH - (r + 1) * cellH;
            string frameName = $"{namePrefix}_{i:D2}";
            GUID id = existingByName.TryGetValue(frameName, out GUID prevId) ? prevId : GUID.Generate();
            Vector2 cellPivot = (perCellPivots != null && i < perCellPivots.Length) ? perCellPivots[i] : pivot;

            rects[i] = new SpriteRect
            {
                name = frameName,
                spriteID = id,
                rect = new Rect(rectX, rectY, cellW, cellH),
                alignment = SpriteAlignment.Custom,
                pivot = cellPivot,
                border = Vector4.zero
            };
            pairs.Add(new SpriteNameFileIdPair(frameName, id));
        }

        dataProvider.SetSpriteRects(rects);
        ISpriteNameFileIdDataProvider nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameFileIdProvider != null)
        {
            nameFileIdProvider.SetNameFileIdPairs(pairs);
        }
        dataProvider.Apply();

        AssetImporter reimporter = dataProvider.targetObject as AssetImporter;
        if (reimporter != null) reimporter.SaveAndReimport();
    }

    private static void ConfigureGroundTexture(string assetPath)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = true;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Bilinear;
        imp.anisoLevel = 8;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
    }

    private static void ConfigureSpriteTexture(string assetPath, Vector2 pivot)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsToUnits = 100f;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;

        TextureImporterSettings settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);

        imp.SaveAndReimport();
    }

    private static BuiltAssets LoadAndCreateAssets()
    {
        BuiltAssets a = new BuiltAssets
        {
            uiSolid = LoadSprite($"{MaterialsDir}/UI_Solid.png"),
            ringSoft = LoadSprite($"{MaterialsDir}/Ring_Soft.png"),
            orbSoft = LoadSprite($"{MaterialsDir}/Orb_Soft.png"),

            playerIdle = LoadSprite("Assets/Textures/player_idle.png"),
            playerRun = LoadSprite("Assets/Textures/player_run.png"),
            playerAttack = LoadSprite("Assets/Textures/player_attack.png"),
            playerHurt = LoadSprite("Assets/Textures/player_hurt.png"),
            knightRunFrames = LoadSpriteSheetFrames("Assets/Textures/knight_run_sheet.png"),
            knightChopFrames = LoadSpriteSheetFrames("Assets/Textures/knight_axe_chop_sheet.png"),
            slashArc = LoadSprite("Assets/Textures/slash_arc.png"),

            bossIdle = LoadSprite("Assets/Textures/boss_idle.png"),
            bossWindup = LoadSprite("Assets/Textures/boss_windup.png"),
            bossSlash = LoadSprite("Assets/Textures/boss_slash.png"),
            bossSlam = LoadSprite("Assets/Textures/boss_slam.png"),
            bossHurt = LoadSprite("Assets/Textures/boss_hurt.png"),

            spider = LoadSprite("Assets/Textures/spider.png"),
            hound = LoadSprite("Assets/Textures/hound.png"),
            knight = LoadSprite("Assets/Textures/knight.png"),
            wraith = LoadSprite("Assets/Textures/wraith.png"),

            tree = LoadSprite("Assets/Textures/tree.png"),
            tree1Variants = LoadSpriteSheetFrames("Assets/Textures/tree1.png"),
            tree2Variants = LoadSpriteSheetFrames("Assets/Textures/tree2.png"),
            bush = LoadSprite("Assets/Textures/bush.png"),
            gravestone = LoadSprite("Assets/Textures/gravestone.png"),
            campfire = LoadSprite("Assets/Textures/campfire.png"),
            chest = LoadSprite("Assets/Textures/chest.png")
        };

        Shader cutoutShader = Shader.Find("Custom/DontStarveCutout") ?? Shader.Find("Sprites/Default");
        a.matSpriteCutout = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_DontStarveSprite.mat", cutoutShader, m =>
        {
            m.SetColor("_Color", Palette.SpritePreserve);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.25f);
        });

        Texture2D groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/ground.png");
        a.matGround = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_GothicGround.mat", Shader.Find("Standard"), m =>
        {
            m.mainTexture = groundTex;
            m.mainTextureScale = new Vector2(28f, 44f);
            m.SetColor("_Color", new Color(0.68f, 0.65f, 0.60f, 1f));
            m.SetFloat("_Glossiness", 0.05f);
            m.SetFloat("_Metallic", 0f);
        });

        a.matPathStone = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_PathStone.mat", Shader.Find("Standard"), m =>
        {
            m.SetColor("_Color", Palette.SlateStone);
            m.SetFloat("_Glossiness", 0.14f);
            m.SetFloat("_Metallic", 0.05f);
        });

        Shader spritesDefault = Shader.Find("Sprites/Default");
        a.matSlashArc = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_SlashArc.mat", spritesDefault, m =>
        {
            m.SetColor("_Color", Palette.BoneParchment);
        });

        a.matTelegraph = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_TelegraphRing.mat", spritesDefault, m =>
        {
            m.SetColor("_Color", Palette.WithAlpha(Palette.CrimsonBright, 0.78f));
        });

        a.matShockwave = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_ShockwaveRing.mat", spritesDefault, m =>
        {
            m.SetColor("_Color", Palette.WithAlpha(Palette.EmberFlame, 0.90f));
        });

        a.matParticleSoft = CreateOrUpdateMaterial($"{MaterialsDir}/Mat_ParticleSoft.mat", spritesDefault, m =>
        {
            m.SetColor("_Color", Palette.SpritePreserve);
        });

        a.uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (a.uiFont == null)
        {
            Font ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (ttf != null)
            {
                a.uiFont = TMP_FontAsset.CreateFontAsset(ttf);
                a.uiFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                AssetDatabase.CreateAsset(a.uiFont, $"{MaterialsDir}/Font_ShadowbladePolish_SDF.asset");
                if (a.uiFont.atlasTexture != null) AssetDatabase.AddObjectToAsset(a.uiFont.atlasTexture, a.uiFont);
                if (a.uiFont.material != null) AssetDatabase.AddObjectToAsset(a.uiFont.material, a.uiFont);
            }
        }

        BuildKnightAnimations(a);
        return a;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning($"[ShadowbladeSceneBuilder] Missing sprite at {path}");
        return s;
    }

    private static Sprite[] LoadSpriteSheetFrames(string path)
    {
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => s.name, StringComparer.Ordinal)
            .ToArray();
        if (frames.Length == 0)
        {
            Debug.LogError($"[ShadowbladeSceneBuilder] No sliced sprites found at {path}");
        }
        return frames;
    }

    private static void BuildKnightAnimations(BuiltAssets a)
    {
        if (a.knightRunFrames == null || a.knightRunFrames.Length < 25)
        {
            throw new InvalidOperationException($"Expected 25 frames in knight_run_sheet.png, got {a.knightRunFrames?.Length ?? 0}");
        }
        if (a.knightChopFrames == null || a.knightChopFrames.Length < 22)
        {
            throw new InvalidOperationException($"Expected 22 frames in knight_axe_chop_sheet.png, got {a.knightChopFrames?.Length ?? 0}");
        }

        Sprite[] idleFrames =
        {
            a.knightChopFrames[0],
            a.knightChopFrames[1],
            a.knightChopFrames[20],
            a.knightChopFrames[21]
        };

        AnimationClip idleClip = CreateOrUpdateSpriteClip($"{AnimationsDir}/Knight_Idle.anim", idleFrames, 6f, true);
        AnimationClip runClip = CreateOrUpdateSpriteClip($"{AnimationsDir}/Knight_Run.anim", a.knightRunFrames, 20f, true);
        AnimationClip attackClip = CreateOrUpdateSpriteClip($"{AnimationsDir}/Knight_Attack.anim", a.knightChopFrames, 52f, false);

        string ctrlPath = $"{AnimationsDir}/PlayerKnight.controller";
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath) != null)
        {
            AssetDatabase.DeleteAsset(ctrlPath);
        }

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsDodging", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState runState = sm.AddState("Run");
        runState.motion = runClip;

        AnimatorState attackState = sm.AddState("Attack");
        attackState.motion = attackClip;

        AnimatorState dodgeState = sm.AddState("Dodge");
        dodgeState.motion = runClip;
        dodgeState.speed = 1.65f;

        AnimatorStateTransition idleToRun = idleState.AddTransition(runState);
        ConfigureInstantTransition(idleToRun, false);
        idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        AnimatorStateTransition runToIdle = runState.AddTransition(idleState);
        ConfigureInstantTransition(runToIdle, false);
        runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
        ConfigureInstantTransition(anyToAttack, false);
        anyToAttack.canTransitionToSelf = true;
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition atkToRun = attackState.AddTransition(runState);
        ConfigureInstantTransition(atkToRun, true);
        atkToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        AnimatorStateTransition atkToIdle = attackState.AddTransition(idleState);
        ConfigureInstantTransition(atkToIdle, true);
        atkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        AnimatorStateTransition anyToDodge = sm.AddAnyStateTransition(dodgeState);
        ConfigureInstantTransition(anyToDodge, false);
        anyToDodge.canTransitionToSelf = false;
        anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "IsDodging");

        AnimatorStateTransition dodgeToRun = dodgeState.AddTransition(runState);
        ConfigureInstantTransition(dodgeToRun, false);
        dodgeToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDodging");
        dodgeToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        AnimatorStateTransition dodgeToIdle = dodgeState.AddTransition(idleState);
        ConfigureInstantTransition(dodgeToIdle, false);
        dodgeToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDodging");
        dodgeToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        a.playerAnimatorController = ctrl;
    }

    private static void ConfigureInstantTransition(AnimatorStateTransition t, bool hasExitTime)
    {
        t.hasExitTime = hasExitTime;
        t.exitTime = hasExitTime ? 1.0f : 0f;
        t.hasFixedDuration = true;
        t.duration = 0f;
    }

    private static AnimationClip CreateOrUpdateSpriteClip(string clipPath, Sprite[] frames, float frameRate, bool loop)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
        {
            AssetDatabase.DeleteAsset(clipPath);
        }

        AnimationClip clip = new AnimationClip
        {
            name = Path.GetFileNameWithoutExtension(clipPath),
            frameRate = frameRate
        };

        EditorCurveBinding binding = new EditorCurveBinding
        {
            path = "",
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = frames[i]
            };
        }
        keys[frames.Length] = new ObjectReferenceKeyframe
        {
            time = frames.Length / frameRate,
            value = loop ? frames[0] : frames[frames.Length - 1]
        };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, clipPath);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static Material CreateOrUpdateMaterial(string path, Shader shader, Action<Material> configure)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            configure?.Invoke(mat);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void CreatePrefabs(BuiltAssets a)
    {
        a.floatingTextPrefab = CreateFloatingTextPrefab(a.uiFont);
        a.shockwavePrefab = CreateShockwavePrefab(a);
        a.lootPickupPrefab = CreateLootPickupPrefab(a);
        a.minionPrefab = CreateSpiderMinionPrefab(a);
    }

    private static GameObject CreateFloatingTextPrefab(TMP_FontAsset font)
    {
        string path = $"{PrefabsDir}/FloatingText.prefab";
        GameObject root = new GameObject("FloatingText");
        TextMeshPro tmp = root.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.text = "+25 XP";
        tmp.fontSize = 4.6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Palette.EmberGold;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        MeshRenderer mr = root.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 60;

        root.AddComponent<FloatingTextBehaviour>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateShockwavePrefab(BuiltAssets a)
    {
        string path = $"{PrefabsDir}/BossShockwave.prefab";
        GameObject root = new GameObject("BossShockwave");

        GameObject visual = new GameObject("Ring");
        visual.transform.SetParent(root.transform, false);
        visual.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = a.ringSoft;
        sr.sharedMaterial = a.matShockwave;
        sr.color = Palette.EmberFlame;
        sr.sortingOrder = 4;

        root.AddComponent<ShockwaveRing>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateLootPickupPrefab(BuiltAssets a)
    {
        string path = $"{PrefabsDir}/LootPickup.prefab";
        GameObject root = new GameObject("LootPickup");
        root.tag = "Loot";
        root.layer = LayerMask.NameToLayer("Interactable");

        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;

        GameObject orb = new GameObject("Orb");
        orb.transform.SetParent(root.transform, false);
        orb.transform.localScale = Vector3.one * 0.9f;
        SpriteRenderer orbSr = orb.AddComponent<SpriteRenderer>();
        orbSr.sprite = a.orbSoft;
        orbSr.sharedMaterial = a.matParticleSoft;
        orbSr.color = Palette.EmberGold;
        orbSr.sortingOrder = 10;

        GameObject ring = new GameObject("GroundBeacon");
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ring.transform.localScale = Vector3.one * 1.15f;
        SpriteRenderer ringSr = ring.AddComponent<SpriteRenderer>();
        ringSr.sprite = a.ringSoft;
        ringSr.sharedMaterial = a.matParticleSoft;
        ringSr.color = Palette.WithAlpha(Palette.EmberGold, 0.7f);
        ringSr.sortingOrder = 2;

        Light glow = root.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 4.2f;
        glow.intensity = 1.6f;
        glow.color = Palette.EmberGold;

        LootPickup pickup = root.AddComponent<LootPickup>();
        pickup.ConfigureVisuals(orbSr, ringSr, glow);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateSpiderMinionPrefab(BuiltAssets a)
    {
        string path = $"{PrefabsDir}/SpiderMinion.prefab";
        GameObject minion = CreateEnemyObject(
            "Spider_Minion",
            Vector3.zero,
            EnemyType.Crawler,
            "Pająk Otchłani",
            36,
            10,
            3.8f,
            1.7f,
            1.6f,
            0.40f,
            25,
            14f,
            a.spider,
            0.95f,
            a
        );
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(minion, path);
        UnityEngine.Object.DestroyImmediate(minion);
        return prefab;
    }

    private static void BuildMainScene(BuiltAssets a)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        ConfigureRenderSettings();
        CreateLightingAndEnvironment(a);

        GameObject managersRoot = new GameObject("_Managers");
        GameManager gm = managersRoot.AddComponent<GameManager>();
        managersRoot.AddComponent<CharacterProgression>();
        InventoryAndEquipment inv = managersRoot.AddComponent<InventoryAndEquipment>();
        inv.SetLootPickupPrefab(a.lootPickupPrefab);
        managersRoot.AddComponent<SoundManager>();
        managersRoot.AddComponent<VFXManager>();
        UIManager ui = managersRoot.AddComponent<UIManager>();

        Transform spawnPoint = new GameObject("PlayerSpawnPoint").transform;
        spawnPoint.position = new Vector3(0f, 0f, 2f);

        GameObject playerObj = CreatePlayer(spawnPoint.position, a);
        CreateCamera(playerObj.transform);

        CreateWorldProps(a);
        CreateCheckpoints(a);
        CreateTreasureChests(a);
        EnemyAI[] worldEnemies = CreateEnemiesAndBoss(a);
        gm.SetSceneReferences(spawnPoint, worldEnemies);

        BuildUiCanvas(ui, gm, a);
        EnsureEventSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
    }

    private static void ConfigureRenderSettings()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.AmbientSky;
        RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
        RenderSettings.ambientGroundColor = Palette.AmbientGround;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Palette.VoidInk;
        RenderSettings.fogStartDistance = 26f;
        RenderSettings.fogEndDistance = 62f;
    }

    private static void CreateLightingAndEnvironment(BuiltAssets a)
    {
        GameObject lightObj = new GameObject("Moonlight_Directional");
        Light dirLight = lightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = Palette.MoonlightKey;
        dirLight.intensity = 0.62f;
        dirLight.shadows = LightShadows.Soft;
        lightObj.transform.rotation = Quaternion.Euler(48f, 34f, 0f);

        GameObject envRoot = new GameObject("_Environment");

        // Ground plane (collider shifted slightly below y=0 so capsule colliders never snag)
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.SetParent(envRoot.transform, false);
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.transform.position = new Vector3(0f, -0.5f, 48f);
        ground.transform.localScale = new Vector3(96f, 1.0f, 148f);
        MeshRenderer groundMr = ground.GetComponent<MeshRenderer>();
        groundMr.sharedMaterial = a.matGround;

        // Stepping stones guiding the eye from Clearing North into the Sanctuary
        for (int i = 0; i < 24; i++)
        {
            float z = 4f + i * 3.55f;
            float x = Mathf.Sin(i * 0.45f) * 1.4f;
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = $"TrailStone_{i}";
            slab.transform.SetParent(envRoot.transform, false);
            slab.layer = LayerMask.NameToLayer("Ground");
            slab.transform.position = new Vector3(x, 0.015f, z);
            slab.transform.rotation = Quaternion.Euler(0f, (i % 2 == 0 ? 8f : -11f), 0f);
            slab.transform.localScale = new Vector3(1.9f, 0.04f, 1.1f);
            UnityEngine.Object.DestroyImmediate(slab.GetComponent<Collider>());
            slab.GetComponent<MeshRenderer>().sharedMaterial = a.matPathStone;
        }

        // Boss sanctuary plinth ring slabs
        GameObject sanctuaryFloor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        sanctuaryFloor.name = "Sanctuary_Dais";
        sanctuaryFloor.transform.SetParent(envRoot.transform, false);
        sanctuaryFloor.layer = LayerMask.NameToLayer("Ground");
        sanctuaryFloor.transform.position = new Vector3(0f, 0.01f, 92f);
        sanctuaryFloor.transform.localScale = new Vector3(18f, 0.03f, 18f);
        UnityEngine.Object.DestroyImmediate(sanctuaryFloor.GetComponent<Collider>());
        sanctuaryFloor.GetComponent<MeshRenderer>().sharedMaterial = a.matPathStone;

        // Invisible arena perimeter walls
        CreateBoundaryWall(envRoot.transform, "Wall_West", new Vector3(-22f, 1.5f, 48f), new Vector3(1f, 4f, 120f));
        CreateBoundaryWall(envRoot.transform, "Wall_East", new Vector3(22f, 1.5f, 48f), new Vector3(1f, 4f, 120f));
        CreateBoundaryWall(envRoot.transform, "Wall_South", new Vector3(0f, 1.5f, -6f), new Vector3(45f, 4f, 1f));
        CreateBoundaryWall(envRoot.transform, "Wall_North", new Vector3(0f, 1.5f, 105f), new Vector3(45f, 4f, 1f));
    }

    private static void CreateBoundaryWall(Transform parent, string wallName, Vector3 pos, Vector3 size)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(parent, false);
        wall.transform.position = pos;
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = size;
    }

    private static void CreateCamera(Transform playerTransform)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.VoidInk;
        cam.fieldOfView = 46f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 120f;
        camObj.AddComponent<AudioListener>();

        CameraFollow cf = camObj.AddComponent<CameraFollow>();
        cf.SetTarget(playerTransform);
        cf.SnapToTarget();
    }

    private static GameObject CreatePlayer(Vector3 spawnPos, BuiltAssets a)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Player");
        player.transform.position = spawnPos;

        Rigidbody rb = player.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        CapsuleCollider col = player.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.0f, 0f);
        col.height = 1.9f;
        col.radius = 0.45f;

        GameObject spriteObj = new GameObject("Sprite");
        spriteObj.transform.SetParent(player.transform, false);
        spriteObj.transform.localScale = Vector3.one;

        Sprite defaultKnightSprite = a.knightChopFrames != null && a.knightChopFrames.Length > 0
            ? a.knightChopFrames[0]
            : a.playerIdle;
        Sprite runFallback = a.knightRunFrames != null && a.knightRunFrames.Length > 0
            ? a.knightRunFrames[0]
            : a.playerRun;
        Sprite attackFallback = a.knightChopFrames != null && a.knightChopFrames.Length > 9
            ? a.knightChopFrames[9]
            : a.playerAttack;

        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = defaultKnightSprite;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.color = Palette.SpritePreserve;
        sr.sortingOrder = 15;

        Animator anim = spriteObj.AddComponent<Animator>();
        anim.runtimeAnimatorController = a.playerAnimatorController;

        BillboardSprite bb = spriteObj.AddComponent<BillboardSprite>();
        bb.Configure(spriteObj.transform, false, false, 35f, true);

        // Personal warm hero lantern light so protagonist always reads crisply
        GameObject lanternObj = new GameObject("HeroLantern");
        lanternObj.transform.SetParent(player.transform, false);
        lanternObj.transform.localPosition = new Vector3(0f, 2.2f, -0.4f);
        Light lantern = lanternObj.AddComponent<Light>();
        lantern.type = LightType.Point;
        lantern.color = Palette.LanternWarm;
        lantern.range = 9.5f;
        lantern.intensity = 1.85f;

        // Slash arc effect child
        GameObject slashObj = new GameObject("SlashArc");
        slashObj.transform.SetParent(player.transform, false);
        slashObj.transform.localPosition = new Vector3(0f, 0.6f, 1.3f);
        SpriteRenderer slashSr = slashObj.AddComponent<SpriteRenderer>();
        slashSr.sprite = a.slashArc;
        slashSr.sharedMaterial = a.matSlashArc;
        slashSr.color = Palette.BoneParchment;
        slashSr.sortingOrder = 22;
        slashObj.SetActive(false);

        PlayerController pc = player.AddComponent<PlayerController>();
        pc.ConfigureVisuals(
            sr,
            defaultKnightSprite,
            runFallback,
            attackFallback,
            defaultKnightSprite,
            slashObj.transform,
            slashSr,
            LayerMask.GetMask("Enemy"),
            anim
        );

        return player;
    }

    private static void CreateWorldProps(BuiltAssets a)
    {
        if (a.tree1Variants == null || a.tree1Variants.Length < 15)
        {
            throw new InvalidOperationException($"Expected 15 sprites in Assets/Textures/tree1.png, got {a.tree1Variants?.Length ?? 0}");
        }
        if (a.tree2Variants == null || a.tree2Variants.Length < 15)
        {
            throw new InvalidOperationException($"Expected 15 sprites in Assets/Textures/tree2.png, got {a.tree2Variants?.Length ?? 0}");
        }

        GameObject propsRoot = new GameObject("_WorldProps");

        // Thorny bushes around clearings & flank trails
        Vector3[] bushCoords =
        {
            new Vector3(-7.5f, 0f, 4f), new Vector3(7.8f, 0f, 5f),
            new Vector3(-6.2f, 0f, 15f), new Vector3(6.8f, 0f, 17f),
            new Vector3(-13.5f, 0f, 31f), new Vector3(-7.5f, 0f, 34f),
            new Vector3(8.5f, 0f, 36f), new Vector3(12f, 0f, 42f),
            new Vector3(-7.5f, 0f, 50f), new Vector3(8.5f, 0f, 52f),
            new Vector3(-10f, 0f, 65f), new Vector3(10.5f, 0f, 66f),
            new Vector3(-12f, 0f, 83f), new Vector3(12f, 0f, 83f),
            new Vector3(-12.5f, 0f, 96f), new Vector3(12.5f, 0f, 96f)
        };

        // Gravestones lining the haunted cemetery & Boss Sanctuary
        Vector3[] graveCoords =
        {
            new Vector3(-5.5f, 0f, 50f), new Vector3(5.8f, 0f, 51f),
            new Vector3(-8.5f, 0f, 56f), new Vector3(9.2f, 0f, 56.5f),
            new Vector3(-5.2f, 0f, 61f), new Vector3(7.4f, 0f, 63f),
            new Vector3(-9.0f, 0f, 69f), new Vector3(8.8f, 0f, 70f),
            new Vector3(-9.5f, 0f, 82f), new Vector3(9.5f, 0f, 82f),
            new Vector3(-11.5f, 0f, 90f), new Vector3(11.5f, 0f, 90f),
            new Vector3(-8.5f, 0f, 98f), new Vector3(8.5f, 0f, 98f)
        };

        // Boss sanctuary braziers (6 lit gothic fire sconces framing the arena)
        Vector3[] brazierCoords =
        {
            new Vector3(-7.5f, 0f, 84f), new Vector3(7.5f, 0f, 84f),
            new Vector3(-9.0f, 0f, 92f), new Vector3(9.0f, 0f, 92f),
            new Vector3(-6.5f, 0f, 98f), new Vector3(6.5f, 0f, 98f)
        };

        Vector2[] gameplayObstacles =
        {
            new Vector2(0f, 2f),
            new Vector2(-3.6f, 5.2f), new Vector2(0f, 45.5f), new Vector2(-4.5f, 75f),
            new Vector2(4.2f, 5.8f), new Vector2(-11.2f, 33f), new Vector2(11.0f, 60f),
            new Vector2(-3.5f, 20.5f), new Vector2(4.5f, 24.5f), new Vector2(-9.5f, 29.0f),
            new Vector2(-4.0f, 35.0f), new Vector2(5.0f, 38.5f),
            new Vector2(-5.5f, 54.5f), new Vector2(6.0f, 58.0f),
            new Vector2(-4.5f, 66.5f), new Vector2(4.5f, 69.0f),
            new Vector2(0f, 93f)
        };

        var rng = new System.Random(7331);
        List<Vector3> treeCoords = GenerateRandomTreePositions(rng, bushCoords, graveCoords, brazierCoords, gameplayObstacles);

        for (int i = 0; i < treeCoords.Count; i++)
        {
            Vector3 pos = treeCoords[i];
            float tree2Weight = pos.z >= 48f ? 0.65f : 0.40f;
            Sprite[] pool = rng.NextDouble() < tree2Weight ? a.tree2Variants : a.tree1Variants;
            Sprite chosen = pool[rng.Next(pool.Length)];

            float minScale = Mathf.Abs(pos.x) > 15.5f ? 1.30f : 1.18f;
            float maxScale = Mathf.Abs(pos.x) > 15.5f ? 1.72f : 1.58f;
            float scale = minScale + (float)rng.NextDouble() * (maxScale - minScale);
            bool flipX = rng.NextDouble() < 0.5;

            CreatePropSprite(propsRoot.transform, $"Tree_{i}", pos, chosen, scale, a, true, 6, true, flipX);
        }

        for (int i = 0; i < bushCoords.Length; i++)
        {
            float scale = 1.35f + (i % 3) * 0.18f;
            CreatePropSprite(propsRoot.transform, $"Bush_{i}", bushCoords[i], a.bush, scale, a, true, 5, false);
        }

        for (int i = 0; i < graveCoords.Length; i++)
        {
            float scale = 1.25f + (i % 2) * 0.15f;
            CreatePropSprite(propsRoot.transform, $"Gravestone_{i}", graveCoords[i], a.gravestone, scale, a, false, 7, false);
        }

        for (int i = 0; i < brazierCoords.Length; i++)
        {
            GameObject brazier = new GameObject($"SanctuaryBrazier_{i}");
            brazier.transform.SetParent(propsRoot.transform, false);
            brazier.transform.position = brazierCoords[i];

            GameObject spriteChild = new GameObject("Sprite");
            spriteChild.transform.SetParent(brazier.transform, false);
            spriteChild.transform.localScale = Vector3.one * 1.15f;
            SpriteRenderer sr = spriteChild.AddComponent<SpriteRenderer>();
            sr.sprite = a.campfire;
            sr.sharedMaterial = a.matSpriteCutout;
            sr.color = Palette.EmberFlame;
            sr.sortingOrder = 9;
            spriteChild.AddComponent<BillboardSprite>().Configure(spriteChild.transform, false, false, 35f);

            Light l = brazier.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.EmberFlame;
            l.range = 12f;
            l.intensity = 3.2f;
            brazier.AddComponent<CampfireLightFlicker>();
        }
    }

    private static List<Vector3> GenerateRandomTreePositions(
        System.Random rng,
        Vector3[] bushCoords,
        Vector3[] graveCoords,
        Vector3[] brazierCoords,
        Vector2[] gameplayObstacles)
    {
        const int targetTreeCount = 92;
        const int maxAttempts = 2500;
        const float minTreeSpacing = 3.1f;

        var placed = new List<Vector3>(targetTreeCount);

        // First sample a few perimeter framing trees around the starting clearing and north backdrop
        int clearingFraming = 0;
        for (int attempt = 0; attempt < 250 && clearingFraming < 10; attempt++)
        {
            float sign = (attempt % 2 == 0) ? -1f : 1f;
            float x = sign * (7.6f + (float)rng.NextDouble() * 7.8f);
            float z = -0.5f + (float)rng.NextDouble() * 16.5f;
            Vector2 candidate = new Vector2(x, z);
            if (IsTreeSpotClear(candidate, placed, bushCoords, graveCoords, brazierCoords, gameplayObstacles, minTreeSpacing))
            {
                placed.Add(new Vector3(x, 0f, z));
                clearingFraming++;
            }
        }

        int northBackdrop = 0;
        for (int attempt = 0; attempt < 200 && northBackdrop < 8; attempt++)
        {
            float x = -18.5f + (float)rng.NextDouble() * 37.0f;
            float z = 100.8f + (float)rng.NextDouble() * 2.7f;
            Vector2 candidate = new Vector2(x, z);
            if (IsTreeSpotClear(candidate, placed, bushCoords, graveCoords, brazierCoords, gameplayObstacles, minTreeSpacing))
            {
                placed.Add(new Vector3(x, 0f, z));
                northBackdrop++;
            }
        }

        // General Poisson-like organic scatter across the entire forest belt
        for (int attempt = 0; attempt < maxAttempts && placed.Count < targetTreeCount; attempt++)
        {
            float x = -21.0f + (float)rng.NextDouble() * 42.0f;
            float z = -4.0f + (float)rng.NextDouble() * 107.5f;
            Vector2 candidate = new Vector2(x, z);
            if (IsTreeSpotClear(candidate, placed, bushCoords, graveCoords, brazierCoords, gameplayObstacles, minTreeSpacing))
            {
                placed.Add(new Vector3(x, 0f, z));
            }
        }

        return placed;
    }

    private static bool IsTreeSpotClear(
        Vector2 p,
        List<Vector3> placedTrees,
        Vector3[] bushCoords,
        Vector3[] graveCoords,
        Vector3[] brazierCoords,
        Vector2[] gameplayObstacles,
        float minTreeSpacing)
    {
        float absX = Mathf.Abs(p.x);

        // Starting camera sightline & clearing
        if (absX < 7.2f && p.y < 11.5f) return false;
        // Central combat trail corridor
        if (absX < 6.4f && p.y < 79.0f) return false;
        // West alcove (Chest_WestAlcove + Spider_3)
        if (p.x > -14.5f && p.x < -5.5f && p.y > 26.5f && p.y < 36.5f) return false;
        // East graveyard alcove (Chest_Graveyard)
        if (p.x > 5.5f && p.x < 14.5f && p.y > 56.0f && p.y < 64.0f) return false;
        // Boss Gate checkpoint radius 4.2m
        if ((p - new Vector2(-4.5f, 75f)).sqrMagnitude < 4.2f * 4.2f) return false;
        // Boss Sanctuary arena & dais
        if (absX < 12.2f && p.y > 78.0f && p.y < 100.5f) return false;

        float minTreeSq = minTreeSpacing * minTreeSpacing;
        for (int i = 0; i < placedTrees.Count; i++)
        {
            float dx = p.x - placedTrees[i].x;
            float dz = p.y - placedTrees[i].z;
            if (dx * dx + dz * dz < minTreeSq) return false;
        }

        const float minPropSq = 2.5f * 2.5f;
        if (!HasClearance(p, bushCoords, minPropSq)) return false;
        if (!HasClearance(p, graveCoords, minPropSq)) return false;
        if (!HasClearance(p, brazierCoords, minPropSq)) return false;

        for (int i = 0; i < gameplayObstacles.Length; i++)
        {
            if ((p - gameplayObstacles[i]).sqrMagnitude < minPropSq) return false;
        }

        return true;
    }

    private static bool HasClearance(Vector2 p, Vector3[] coords, float minSq)
    {
        for (int i = 0; i < coords.Length; i++)
        {
            float dx = p.x - coords[i].x;
            float dz = p.y - coords[i].z;
            if (dx * dx + dz * dz < minSq) return false;
        }
        return true;
    }

    private static void CreatePropSprite(
        Transform parent,
        string propName,
        Vector3 pos,
        Sprite sprite,
        float scale,
        BuiltAssets a,
        bool windSway,
        int sortingOrder,
        bool addCollider,
        bool flipX = false)
    {
        GameObject root = new GameObject(propName);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        if (addCollider)
        {
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 0.45f;
            col.height = 2.0f;
        }

        GameObject spriteObj = new GameObject("Sprite");
        spriteObj.transform.SetParent(root.transform, false);
        spriteObj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.color = Palette.SpritePreserve;
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;

        BillboardSprite bb = spriteObj.AddComponent<BillboardSprite>();
        bb.Configure(spriteObj.transform, false, windSway, 35f);
    }

    private static void CreateCheckpoints(BuiltAssets a)
    {
        GameObject cpRoot = new GameObject("_Checkpoints");
        CreateCheckpointObj(cpRoot.transform, "Checkpoint_Start", "cp_1", "Ognisko Polany Cienia", new Vector3(-3.6f, 0f, 5.2f), a);
        CreateCheckpointObj(cpRoot.transform, "Checkpoint_MidTrail", "cp_2", "Ognisko Ciernistego Traktu", new Vector3(0f, 0f, 45.5f), a);
        CreateCheckpointObj(cpRoot.transform, "Checkpoint_BossGate", "cp_3", "Ognisko przed Bramą Otchłani", new Vector3(-4.5f, 0f, 75f), a);
    }

    private static void CreateCheckpointObj(Transform parent, string objName, string id, string displayName, Vector3 pos, BuiltAssets a)
    {
        GameObject cp = new GameObject(objName);
        cp.tag = "Checkpoint";
        cp.layer = LayerMask.NameToLayer("Interactable");
        cp.transform.SetParent(parent, false);
        cp.transform.position = pos;

        GameObject spriteObj = new GameObject("CampfireSprite");
        spriteObj.transform.SetParent(cp.transform, false);
        spriteObj.transform.localScale = Vector3.one * 1.35f;
        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = a.campfire;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.sortingOrder = 9;
        spriteObj.AddComponent<BillboardSprite>().Configure(spriteObj.transform, false, false, 35f);

        GameObject lightObj = new GameObject("FireLight");
        lightObj.transform.SetParent(cp.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        Light fireLight = lightObj.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = Palette.EmberGold;
        fireLight.range = 13f;
        fireLight.intensity = 3.6f;
        lightObj.AddComponent<CampfireLightFlicker>();

        ParticleSystem ps = cp.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.9f;
        main.startSize = 0.16f;
        main.startSpeed = 1.4f;
        main.startColor = Palette.EmberGold;
        var emission = ps.emission;
        emission.rateOverTime = 8f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.25f;
        var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
        psRenderer.sharedMaterial = a.matParticleSoft;

        Checkpoint comp = cp.AddComponent<Checkpoint>();
        comp.Configure(id, displayName, null, fireLight, sr, ps);
    }

    private static void CreateTreasureChests(BuiltAssets a)
    {
        GameObject chestRoot = new GameObject("_TreasureChests");

        CreateChestObj(
            chestRoot.transform,
            "Chest_Clearing",
            new Vector3(4.2f, 0f, 5.8f),
            new[]
            {
                new Item { id = "scout_blade", itemName = "Stalowe Ostrze Zwiadowcy", type = ItemType.Weapon, rarity = ItemRarity.Rare, attackPower = 20, critBonus = 0.08f },
                new Item { id = "potion_1", itemName = "Eliksir Krwi", type = ItemType.Consumable, rarity = ItemRarity.Common, healthBonus = 40 }
            },
            a
        );

        CreateChestObj(
            chestRoot.transform,
            "Chest_WestAlcove",
            new Vector3(-11.2f, 0f, 33f),
            new[]
            {
                new Item { id = "shadow_mail", itemName = "Kolczuga Cienia", type = ItemType.Armor, rarity = ItemRarity.Epic, defensePower = 15, healthBonus = 55, speedBonus = 0.05f },
                new Item { id = "potion_2", itemName = "Eliksir Krwi", type = ItemType.Consumable, rarity = ItemRarity.Common, healthBonus = 45 }
            },
            a
        );

        CreateChestObj(
            chestRoot.transform,
            "Chest_Graveyard",
            new Vector3(11.0f, 0f, 60f),
            new[]
            {
                new Item { id = "bloodmoon_edge", itemName = "Ostrze Krwawego Księżyca", type = ItemType.Weapon, rarity = ItemRarity.Epic, attackPower = 44, critBonus = 0.14f },
                new Item { id = "potion_3", itemName = "Wielki Eliksir Krwi", type = ItemType.Consumable, rarity = ItemRarity.Rare, healthBonus = 80 }
            },
            a
        );
    }

    private static void CreateChestObj(Transform parent, string objName, Vector3 pos, Item[] items, BuiltAssets a)
    {
        GameObject chest = new GameObject(objName);
        chest.tag = "Chest";
        chest.layer = LayerMask.NameToLayer("Interactable");
        chest.transform.SetParent(parent, false);
        chest.transform.position = pos;

        GameObject spriteObj = new GameObject("ChestSprite");
        spriteObj.transform.SetParent(chest.transform, false);
        spriteObj.transform.localScale = Vector3.one * 2.1f;
        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = a.chest;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.sortingOrder = 9;
        spriteObj.AddComponent<BillboardSprite>().Configure(spriteObj.transform, false, false, 35f);

        GameObject lightObj = new GameObject("ChestGlow");
        lightObj.transform.SetParent(chest.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Palette.EmberGold;
        l.range = 5.5f;
        l.intensity = 2.0f;

        ParticleSystem ps = chest.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = 1.1f;
        main.startSize = 0.12f;
        main.startSpeed = 0.65f;
        main.startColor = Palette.EmberGold;
        var emission = ps.emission;
        emission.rateOverTime = 4f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = a.matParticleSoft;

        TreasureChest tc = chest.AddComponent<TreasureChest>();
        tc.Configure(items, sr, l, ps);
    }

    private static EnemyAI[] CreateEnemiesAndBoss(BuiltAssets a)
    {
        GameObject enemiesRoot = new GameObject("_Enemies");
        var list = new List<EnemyAI>();

        list.Add(CreateEnemyObject("Spider_1", new Vector3(-3.5f, 0f, 20.5f), EnemyType.Crawler, "Mroczny Pająk Cienia", 55, 11, 3.4f, 1.85f, 1.7f, 0.45f, 40, 12.5f, a.spider, 1.15f, a).GetComponent<EnemyAI>());
        list.Add(CreateEnemyObject("Spider_2", new Vector3(4.5f, 0f, 24.5f), EnemyType.Crawler, "Mroczny Pająk Cienia", 55, 11, 3.4f, 1.85f, 1.7f, 0.45f, 40, 12.5f, a.spider, 1.15f, a).GetComponent<EnemyAI>());
        list.Add(CreateEnemyObject("Spider_3", new Vector3(-9.5f, 0f, 29.0f), EnemyType.Crawler, "Strażnik Skrzyni", 65, 13, 3.5f, 1.85f, 1.6f, 0.45f, 50, 11.5f, a.spider, 1.25f, a).GetComponent<EnemyAI>());

        list.Add(CreateEnemyObject("Hound_1", new Vector3(-4.0f, 0f, 35.0f), EnemyType.Hound, "Ogar Otchłani", 80, 16, 4.4f, 2.0f, 1.5f, 0.42f, 65, 13.5f, a.hound, 1.25f, a).GetComponent<EnemyAI>());
        list.Add(CreateEnemyObject("Hound_2", new Vector3(5.0f, 0f, 38.5f), EnemyType.Hound, "Ogar Otchłani", 80, 16, 4.4f, 2.0f, 1.5f, 0.42f, 65, 13.5f, a.hound, 1.25f, a).GetComponent<EnemyAI>());

        list.Add(CreateEnemyObject("Wraith_1", new Vector3(-5.5f, 0f, 54.5f), EnemyType.Wraith, "Widmo Cmentarza", 110, 22, 3.6f, 2.2f, 1.8f, 0.50f, 90, 13.5f, a.wraith, 1.25f, a).GetComponent<EnemyAI>());
        list.Add(CreateEnemyObject("Wraith_2", new Vector3(6.0f, 0f, 58.0f), EnemyType.Wraith, "Widmo Cmentarza", 110, 22, 3.6f, 2.2f, 1.8f, 0.50f, 90, 13.5f, a.wraith, 1.25f, a).GetComponent<EnemyAI>());

        list.Add(CreateEnemyObject("Knight_1", new Vector3(-4.5f, 0f, 66.5f), EnemyType.Knight, "Pusty Rycerz", 155, 28, 2.9f, 2.4f, 2.0f, 0.55f, 130, 13.5f, a.knight, 1.18f, a).GetComponent<EnemyAI>());
        list.Add(CreateEnemyObject("Knight_2", new Vector3(4.5f, 0f, 69.0f), EnemyType.Knight, "Pusty Rycerz", 155, 28, 2.9f, 2.4f, 2.0f, 0.55f, 130, 13.5f, a.knight, 1.18f, a).GetComponent<EnemyAI>());

        foreach (var e in list)
        {
            e.transform.SetParent(enemiesRoot.transform, true);
        }

        // Boss Malakor in the Northern Sanctuary
        GameObject bossObj = CreateBossObject(new Vector3(0f, 0f, 93f), a);
        bossObj.transform.SetParent(enemiesRoot.transform, true);
        list.Add(bossObj.GetComponent<EnemyAI>());

        return list.ToArray();
    }

    private static GameObject CreateEnemyObject(
        string objName,
        Vector3 pos,
        EnemyType type,
        string displayName,
        int hp,
        int atk,
        float speed,
        float range,
        float cooldown,
        float windup,
        int xp,
        float aggro,
        Sprite sprite,
        float spriteScale,
        BuiltAssets a)
    {
        GameObject enemy = new GameObject(objName);
        enemy.tag = "Enemy";
        enemy.layer = LayerMask.NameToLayer("Enemy");
        enemy.transform.position = pos;

        Rigidbody rb = enemy.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 6f;

        CapsuleCollider col = enemy.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.0f, 0f);
        col.height = 1.9f;
        col.radius = 0.55f;

        GameObject spriteObj = new GameObject("Sprite");
        spriteObj.transform.SetParent(enemy.transform, false);
        spriteObj.transform.localScale = new Vector3(spriteScale, spriteScale, 1f);
        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.color = Palette.SpritePreserve;
        sr.sortingOrder = 12;
        spriteObj.AddComponent<BillboardSprite>().Configure(spriteObj.transform, true, false, 35f);

        GameObject telegraph = CreateTelegraphRing(enemy.transform, range * 1.45f, a);
        EnemyHealthBar hpBar = CreateEnemyHealthBar(enemy.transform, 2.35f, a);

        EnemyAI ai = enemy.AddComponent<EnemyAI>();
        ai.enemyType = type;
        ai.enemyName = displayName;
        ai.maxHealth = hp;
        ai.attackPower = atk;
        ai.moveSpeed = speed;
        ai.attackRange = range;
        ai.attackCooldown = cooldown;
        ai.windupDuration = windup;
        ai.xpReward = xp;
        ai.SetAggroRange(aggro);
        ai.ConfigureVisuals(sr, telegraph, hpBar);

        return enemy;
    }

    private static GameObject CreateBossObject(Vector3 pos, BuiltAssets a)
    {
        GameObject boss = new GameObject("Boss_Malakor");
        boss.tag = "Boss";
        boss.layer = LayerMask.NameToLayer("Enemy");
        boss.transform.position = pos;

        Rigidbody rb = boss.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        rb.mass = 4f;
        rb.linearDamping = 8f;

        CapsuleCollider col = boss.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.height = 3.0f;
        col.radius = 0.95f;

        GameObject spriteObj = new GameObject("Sprite");
        spriteObj.transform.SetParent(boss.transform, false);
        spriteObj.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
        SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
        sr.sprite = a.bossIdle;
        sr.sharedMaterial = a.matSpriteCutout;
        sr.color = Palette.SpritePreserve;
        sr.sortingOrder = 14;
        spriteObj.AddComponent<BillboardSprite>().Configure(spriteObj.transform, true, false, 35f);

        GameObject auraLightObj = new GameObject("BossAuraLight");
        auraLightObj.transform.SetParent(boss.transform, false);
        auraLightObj.transform.localPosition = new Vector3(0f, 2.5f, -0.5f);
        Light auraLight = auraLightObj.AddComponent<Light>();
        auraLight.type = LightType.Point;
        auraLight.color = Palette.CrimsonBlood;
        auraLight.range = 10f;
        auraLight.intensity = 2.2f;

        GameObject telegraph = CreateTelegraphRing(boss.transform, 4.8f, a);

        BossMalakor malakor = boss.AddComponent<BossMalakor>();
        malakor.ConfigureVisuals(sr, telegraph, null);
        malakor.ConfigureBossAssets(
            a.bossIdle,
            a.bossWindup,
            a.bossSlash,
            a.bossSlam,
            a.bossHurt,
            a.shockwavePrefab,
            a.minionPrefab
        );

        return boss;
    }

    private static GameObject CreateTelegraphRing(Transform parent, float diameter, BuiltAssets a)
    {
        GameObject ring = new GameObject("TelegraphRing");
        ring.transform.SetParent(parent, false);
        ring.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ring.transform.localScale = Vector3.one * diameter;

        SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = a.ringSoft;
        sr.sharedMaterial = a.matTelegraph;
        sr.color = Palette.WithAlpha(Palette.CrimsonBright, 0.78f);
        sr.sortingOrder = 3;

        ring.SetActive(false);
        return ring;
    }

    private static EnemyHealthBar CreateEnemyHealthBar(Transform parent, float yOffset, BuiltAssets a)
    {
        GameObject container = new GameObject("EnemyHealthBar");
        container.transform.SetParent(parent, false);
        container.transform.localPosition = new Vector3(0f, yOffset, 0f);

        GameObject bgObj = new GameObject("Bg");
        bgObj.transform.SetParent(container.transform, false);
        // UI_Solid is 8x8 @ 100 PPU -> 0.08 world units wide; scale 16x = 1.28m wide
        bgObj.transform.localScale = new Vector3(16f, 2.2f, 1f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = a.uiSolid;
        bgSr.sharedMaterial = a.matParticleSoft;
        bgSr.color = Palette.VoidInkScrim;
        bgSr.sortingOrder = 25;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(container.transform, false);
        fillObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        fillObj.transform.localScale = new Vector3(15f, 1.5f, 1f);
        SpriteRenderer fillSr = fillObj.AddComponent<SpriteRenderer>();
        fillSr.sprite = a.uiSolid;
        fillSr.sharedMaterial = a.matParticleSoft;
        fillSr.color = Palette.CrimsonBlood;
        fillSr.sortingOrder = 26;

        EnemyHealthBar bar = container.AddComponent<EnemyHealthBar>();
        SerializedObject so = new SerializedObject(bar);
        so.FindProperty("rootContainer").objectReferenceValue = container;
        so.FindProperty("fillTransform").objectReferenceValue = fillObj.transform;
        so.FindProperty("fillRenderer").objectReferenceValue = fillSr;
        so.FindProperty("backgroundRenderer").objectReferenceValue = bgSr;
        so.ApplyModifiedPropertiesWithoutUndo();

        return bar;
    }

    private static void BuildUiCanvas(UIManager ui, GameManager gm, BuiltAssets a)
    {
        GameObject canvasObj = new GameObject("GameCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // 1. Gameplay HUD Root
        GameObject hudRoot = CreateStretchPanel("HudRoot", canvasObj.transform, Palette.Transparent, a.uiSolid, false);

        // Top-Left: Player Status Panel (470px wide -> zero overlap between LevelText and PointsHintText)
        GameObject vitalsPanel = CreateAnchoredPanel("VitalsPanel", hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(470f, 150f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(vitalsPanel, Palette.SlateStone, 2f, a.uiSolid);

        TMP_Text lvlText = CreateTmpLabel("LevelText", vitalsPanel.transform, "POZ. 1  •  0/100 XP", 21, Palette.EmberGold, TextAlignmentOptions.Left, new Vector2(18f, -10f), new Vector2(250f, 30f), new Vector2(0f, 1f), a.uiFont);
        TMP_Text ptsHint = CreateTmpLabel("PointsHintText", vitalsPanel.transform, "[C] +2 PKT!", 19, Palette.HealEmerald, TextAlignmentOptions.Right, new Vector2(-18f, -11f), new Vector2(175f, 28f), new Vector2(1f, 1f), a.uiFont, false, FontStyles.Bold);
        ptsHint.gameObject.SetActive(false);

        CreateBar("HealthBar", vitalsPanel.transform, new Vector2(18f, -48f), new Vector2(434f, 28f), Palette.VoidInk, Palette.CrimsonBlood, a.uiSolid, out UnityEngine.UI.Image hpFill);
        TMP_Text hpValueText = CreateTmpLabel("HealthValueText", hpFill.transform.parent, "HP  130 / 130", 17, Palette.BoneParchment, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), a.uiFont, true, FontStyles.Bold);

        CreateBar("StaminaBar", vitalsPanel.transform, new Vector2(18f, -84f), new Vector2(434f, 16f), Palette.VoidInk, Palette.MoonCyan, a.uiSolid, out UnityEngine.UI.Image stamFill);
        CreateBar("XpBar", vitalsPanel.transform, new Vector2(18f, -108f), new Vector2(434f, 14f), Palette.VoidInk, Palette.EmberGold, a.uiSolid, out UnityEngine.UI.Image xpFill);

        // Top-Right: Objective Tracker
        GameObject objPanel = CreateAnchoredPanel("ObjectivePanel", hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(470f, 92f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(objPanel, Palette.SlateStone, 2f, a.uiSolid);
        TMP_Text objectiveText = CreateTmpLabel("ObjectiveText", objPanel.transform, "CEL: Pokonaj Malakora (Północ)", 19, Palette.BoneParchment, TextAlignmentOptions.Left, new Vector2(18f, -12f), new Vector2(434f, 70f), new Vector2(0f, 1f), a.uiFont);

        // Bottom-Left: Equipped Gear Readout
        GameObject eqPanel = CreateAnchoredPanel("EquipmentPanel", hudRoot.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 24f), new Vector2(450f, 78f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(eqPanel, Palette.SlateStone, 2f, a.uiSolid);
        TMP_Text equipmentText = CreateTmpLabel("EquipmentText", eqPanel.transform, "Broń: Rdzawe Ostrze\nZbroja: Skórzany Kaftan", 18, Palette.BoneParchment, TextAlignmentOptions.Left, new Vector2(18f, -10f), new Vector2(414f, 58f), new Vector2(0f, 1f), a.uiFont);

        // Bottom-Right: Controls Strip
        GameObject ctrlPanel = CreateAnchoredPanel("ControlsPanel", hudRoot.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(610f, 44f), Palette.VoidInkScrim, a.uiSolid);
        AddCrispBorder(ctrlPanel, Palette.SlateStoneSoft, 1.5f, a.uiSolid);
        CreateTmpLabel("ControlsText", ctrlPanel.transform, "WASD Ruch  |  Spacja/LPM Atak  |  Shift Unik  |  E Użyj  |  C Postać  |  Esc Pauza", 16, Palette.MutedBone, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), a.uiFont, true);

        // Top-Center: Boss Health Bar
        GameObject bossBarRoot = CreateAnchoredPanel("BossHealthPanel", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(680f, 84f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(bossBarRoot, Palette.CrimsonBlood, 2f, a.uiSolid);
        TMP_Text bossTitleText = CreateTmpLabel("BossNameText", bossBarRoot.transform, "MALAKOR - WŁADCA CIENIA — FAZA I", 21, Palette.EmberGold, TextAlignmentOptions.Center, new Vector2(0f, -10f), new Vector2(640f, 30f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);
        CreateBar("BossHpBar", bossBarRoot.transform, new Vector2(24f, -44f), new Vector2(632f, 24f), Palette.VoidInk, Palette.CrimsonBlood, a.uiSolid, out UnityEngine.UI.Image bossHpFill);
        bossBarRoot.SetActive(false);

        // Bottom-Center: Interactive Prompt
        GameObject promptRoot = CreateAnchoredPanel("PromptPanel", hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(540f, 52f), Palette.VoidInkScrim, a.uiSolid);
        AddCrispBorder(promptRoot, Palette.EmberGold, 2f, a.uiSolid);
        TMP_Text promptText = CreateTmpLabel("PromptText", promptRoot.transform, "[E] Interakcja", 22, Palette.EmberGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), a.uiFont, true, FontStyles.Bold);
        promptRoot.SetActive(false);

        // Screen Flash & Milestone Banner
        UnityEngine.UI.Image screenFlash = CreateStretchPanel("ScreenFlash", canvasObj.transform, Palette.Transparent, a.uiSolid, false).GetComponent<UnityEngine.UI.Image>();
        screenFlash.gameObject.SetActive(false);

        GameObject bannerObj = CreateAnchoredPanel("LevelUpBanner", canvasObj.transform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580f, 112f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(bannerObj, Palette.EmberGold, 3f, a.uiSolid);
        TMP_Text bannerText = CreateTmpLabel("LevelUpBannerText", bannerObj.transform, "AWANS! POZIOM 2", 30, Palette.EmberGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), a.uiFont, true, FontStyles.Bold);
        bannerObj.SetActive(false);

        // 2. Title Screen (unobstructed center clearing showcasing Hero, Campfire, and Chest)
        GameObject titlePanel = CreateStretchPanel("TitlePanel", canvasObj.transform, Palette.WithAlpha(Palette.VoidInk, 0.24f), a.uiSolid, true);

        GameObject titleHeader = CreateAnchoredPanel("TitleHeader", titlePanel.transform, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 166f), Palette.WithAlpha(Palette.VoidInk, 0.76f), a.uiSolid);
        AddCrispBorder(titleHeader, Palette.EmberGold, 2f, a.uiSolid);
        CreateTmpLabel("TitleLogo", titleHeader.transform, "SHADOWBLADE", 74, Palette.EmberGold, TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(720f, 86f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);
        CreateTmpLabel("TitleSubtitle", titleHeader.transform, "GOTYCKIE ACTION RPG  •  LAS CIENIA", 22, Palette.MutedBone, TextAlignmentOptions.Center, new Vector2(0f, -110f), new Vector2(680f, 34f), new Vector2(0.5f, 1f), a.uiFont);

        GameObject titleFooter = CreateAnchoredPanel("TitleFooter", titlePanel.transform, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 128f), Palette.WithAlpha(Palette.VoidInk, 0.78f), a.uiSolid);
        AddCrispBorder(titleFooter, Palette.SlateStone, 2f, a.uiSolid);
        TMP_Text titlePrompt = CreateTmpLabel("TitlePrompt", titleFooter.transform, "NACIŚNIJ SPACJĘ LUB KLIKNIJ PONIŻEJ", 18, Palette.BoneParchment, TextAlignmentOptions.Center, new Vector2(0f, -14f), new Vector2(520f, 28f), new Vector2(0.5f, 1f), a.uiFont);

        CreateStyledButton("StartGameBtn", titleFooter.transform, "ROZPOCZNIJ GRĘ", new Vector2(-120f, -52f), new Vector2(230f, 54f), Palette.CrimsonBlood, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.StartGame);
        CreateStyledButton("QuitFromTitleBtn", titleFooter.transform, "WYJŚCIE", new Vector2(125f, -52f), new Vector2(200f, 54f), Palette.SlateStone, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.QuitGame);

        // 3. Character Sheet Panel [C]
        GameObject charPanel = CreateStretchPanel("CharacterSheetOverlay", canvasObj.transform, Palette.VoidInkScrim, a.uiSolid, true);
        GameObject charBox = CreateAnchoredPanel("CharacterSheetBox", charPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 540f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(charBox, Palette.EmberGold, 2.5f, a.uiSolid);
        CreateTmpLabel("CharTitle", charBox.transform, "KARTA POSTACI I ROZWÓJ", 32, Palette.EmberGold, TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(680f, 44f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);
        TMP_Text charStats = CreateTmpLabel("CharStatsText", charBox.transform, "", 21, Palette.BoneParchment, TextAlignmentOptions.TopLeft, new Vector2(40f, -86f), new Vector2(680f, 280f), new Vector2(0f, 1f), a.uiFont);
        CreateStyledIntButton("AddStrBtn", charBox.transform, "+1 SIŁA (STR)", new Vector2(-220f, -394f), new Vector2(200f, 50f), Palette.CrimsonBlood, Palette.BoneParchment, a.uiSolid, a.uiFont, ui.AllocateAttributeFromUI, 0);
        CreateStyledIntButton("AddAgiBtn", charBox.transform, "+1 ZWINNOŚĆ (AGI)", new Vector2(0f, -394f), new Vector2(215f, 50f), Palette.SlateStone, Palette.MoonCyan, a.uiSolid, a.uiFont, ui.AllocateAttributeFromUI, 1);
        CreateStyledIntButton("AddEndBtn", charBox.transform, "+1 WYTRZYM. (END)", new Vector2(225f, -394f), new Vector2(215f, 50f), Palette.PineShadow, Palette.HealEmerald, a.uiSolid, a.uiFont, ui.AllocateAttributeFromUI, 2);
        CreateStyledButton("CloseCharBtn", charBox.transform, "ZAMKNIJ [C]", new Vector2(0f, -464f), new Vector2(220f, 48f), Palette.SlateStone, Palette.BoneParchment, a.uiSolid, a.uiFont, ui.CloseCharacterSheet);
        charPanel.SetActive(false);

        // 4. Pause + Audio Settings Panel [Esc]
        GameObject pausePanel = CreateStretchPanel("PauseOverlay", canvasObj.transform, Palette.VoidInkScrim, a.uiSolid, true);
        GameObject pauseBox = CreateAnchoredPanel("PauseBox", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 490f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(pauseBox, Palette.EmberGold, 2.5f, a.uiSolid);
        CreateTmpLabel("PauseTitle", pauseBox.transform, "PAUZA", 38, Palette.EmberGold, TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(480f, 48f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);

        CreateTmpLabel("MusicLbl", pauseBox.transform, "Głośność Muzyki / Tła", 20, Palette.BoneParchment, TextAlignmentOptions.Left, new Vector2(50f, -98f), new Vector2(300f, 28f), new Vector2(0f, 1f), a.uiFont);
        UnityEngine.UI.Slider musicSlider = CreateStyledSlider("MusicSlider", pauseBox.transform, new Vector2(50f, -134f), new Vector2(460f, 28f), Palette.EmberGold, a.uiSolid);

        CreateTmpLabel("SfxLbl", pauseBox.transform, "Głośność Efektów (SFX)", 20, Palette.BoneParchment, TextAlignmentOptions.Left, new Vector2(50f, -180f), new Vector2(300f, 28f), new Vector2(0f, 1f), a.uiFont);
        UnityEngine.UI.Slider sfxSlider = CreateStyledSlider("SfxSlider", pauseBox.transform, new Vector2(50f, -216f), new Vector2(460f, 28f), Palette.MoonCyan, a.uiSolid);

        CreateStyledButton("ResumeBtn", pauseBox.transform, "WZNÓW GRĘ", new Vector2(0f, -276f), new Vector2(280f, 48f), Palette.CrimsonBlood, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.TogglePause);
        CreateStyledButton("RestartPauseBtn", pauseBox.transform, "ZAGRAJ OD NOWA", new Vector2(0f, -334f), new Vector2(280f, 46f), Palette.SlateStone, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.RestartGame);
        CreateStyledButton("TitlePauseBtn", pauseBox.transform, "MENU GŁÓWNE", new Vector2(-115f, -392f), new Vector2(210f, 46f), Palette.SlateStone, Palette.MutedBone, a.uiSolid, a.uiFont, gm.ReturnToTitle);
        CreateStyledButton("QuitPauseBtn", pauseBox.transform, "WYJŚCIE", new Vector2(115f, -392f), new Vector2(210f, 46f), Palette.VoidInk, Palette.MutedBone, a.uiSolid, a.uiFont, gm.QuitGame);
        pausePanel.SetActive(false);

        // 5. Game Over Panel
        GameObject goPanel = CreateStretchPanel("GameOverOverlay", canvasObj.transform, Palette.VoidInkScrim, a.uiSolid, true);
        GameObject goBox = CreateAnchoredPanel("GameOverBox", goPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 410f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(goBox, Palette.CrimsonBlood, 3f, a.uiSolid);
        CreateTmpLabel("GameOverTitle", goBox.transform, "POLEGŁEŚ W CIENIU", 42, Palette.CrimsonBright, TextAlignmentOptions.Center, new Vector2(0f, -28f), new Vector2(560f, 54f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);
        TMP_Text goStats = CreateTmpLabel("GameOverStats", goBox.transform, "", 21, Palette.BoneParchment, TextAlignmentOptions.Center, new Vector2(0f, -102f), new Vector2(540f, 120f), new Vector2(0.5f, 1f), a.uiFont);
        CreateStyledButton("RespawnBtn", goBox.transform, "ODRODŹ PRZY OGNISKU", new Vector2(0f, -242f), new Vector2(320f, 52f), Palette.EmberGold, Palette.VoidInk, a.uiSolid, a.uiFont, gm.RespawnAtCheckpoint);
        CreateStyledButton("RestartGoBtn", goBox.transform, "NOWA GRA", new Vector2(-120f, -310f), new Vector2(210f, 48f), Palette.SlateStone, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.RestartGame);
        CreateStyledButton("MenuGoBtn", goBox.transform, "MENU GŁÓWNE", new Vector2(120f, -310f), new Vector2(210f, 48f), Palette.VoidInk, Palette.MutedBone, a.uiSolid, a.uiFont, gm.ReturnToTitle);
        goPanel.SetActive(false);

        // 6. Victory Panel
        GameObject vicPanel = CreateStretchPanel("VictoryOverlay", canvasObj.transform, Palette.VoidInkScrim, a.uiSolid, true);
        GameObject vicBox = CreateAnchoredPanel("VictoryBox", vicPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 420f), Palette.CharcoalPanel, a.uiSolid);
        AddCrispBorder(vicBox, Palette.EmberGold, 3f, a.uiSolid);
        CreateTmpLabel("VictoryTitle", vicBox.transform, "ZWYCIĘSTWO!", 46, Palette.EmberGold, TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(600f, 56f), new Vector2(0.5f, 1f), a.uiFont, false, FontStyles.Bold);
        CreateTmpLabel("VictorySub", vicBox.transform, "Malakor, Władca Cienia, został pokonany!", 23, Palette.HealEmerald, TextAlignmentOptions.Center, new Vector2(0f, -86f), new Vector2(600f, 34f), new Vector2(0.5f, 1f), a.uiFont);
        TMP_Text vicStats = CreateTmpLabel("VictoryStats", vicBox.transform, "", 21, Palette.BoneParchment, TextAlignmentOptions.Center, new Vector2(0f, -138f), new Vector2(580f, 124f), new Vector2(0.5f, 1f), a.uiFont);
        CreateStyledButton("PlayAgainBtn", vicBox.transform, "ZAGRAJ PONOWNIE", new Vector2(-130f, -304f), new Vector2(235f, 52f), Palette.CrimsonBlood, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.RestartGame);
        CreateStyledButton("MenuVicBtn", vicBox.transform, "MENU GŁÓWNE", new Vector2(130f, -304f), new Vector2(235f, 52f), Palette.SlateStone, Palette.BoneParchment, a.uiSolid, a.uiFont, gm.ReturnToTitle);
        vicPanel.SetActive(false);

        // 7. Fullscreen Transition Fade Overlay
        UnityEngine.UI.Image fadeImg = CreateStretchPanel("FadeOverlay", canvasObj.transform, Palette.Transparent, a.uiSolid, false).GetComponent<UnityEngine.UI.Image>();

        ui.ConfigureReferences(
            hudRoot,
            hpFill,
            hpValueText,
            stamFill,
            xpFill,
            lvlText,
            ptsHint,
            objectiveText,
            equipmentText,
            bossBarRoot,
            bossTitleText,
            bossHpFill,
            promptRoot,
            promptText,
            a.floatingTextPrefab,
            screenFlash,
            bannerObj.GetComponent<RectTransform>(),
            bannerText,
            titlePanel,
            titlePrompt,
            charPanel,
            charStats,
            pausePanel,
            musicSlider,
            sfxSlider,
            goPanel,
            goStats,
            vicPanel,
            vicStats,
            fadeImg
        );
    }

    private static GameObject CreateStretchPanel(string name, Transform parent, Color bgColor, Sprite solidSprite, bool raycastTarget)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.sprite = solidSprite;
        img.color = bgColor;
        img.raycastTarget = raycastTarget;
        return go;
    }

    private static GameObject CreateAnchoredPanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color bgColor,
        Sprite solidSprite)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.sprite = solidSprite;
        img.color = bgColor;
        img.raycastTarget = false;
        return go;
    }

    private static void AddCrispBorder(GameObject go, Color color, float thickness, Sprite solidSprite)
    {
        CreateBorderEdge("Border_Top", go.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness), color, solidSprite);
        CreateBorderEdge("Border_Bottom", go.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness), color, solidSprite);
        CreateBorderEdge("Border_Left", go.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f), color, solidSprite);
        CreateBorderEdge("Border_Right", go.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f), color, solidSprite);
    }

    private static void CreateBorderEdge(
        string edgeName,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 sizeDelta,
        Color color,
        Sprite solidSprite)
    {
        GameObject edge = new GameObject(edgeName);
        edge.transform.SetParent(parent, false);
        RectTransform rt = edge.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;

        UnityEngine.UI.Image img = edge.AddComponent<UnityEngine.UI.Image>();
        img.sprite = solidSprite;
        img.color = color;
        img.raycastTarget = false;
    }

    private static TMP_Text CreateTmpLabel(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2 pivot,
        TMP_FontAsset font,
        bool stretch = false,
        FontStyles style = FontStyles.Normal)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = new Vector2(pivot.x, pivot.y);
            rt.anchorMax = new Vector2(pivot.x, pivot.y);
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateBar(
        string name,
        Transform parent,
        Vector2 topLeftPos,
        Vector2 size,
        Color bgColor,
        Color fillColor,
        Sprite solidSprite,
        out UnityEngine.UI.Image fillImg)
    {
        GameObject bg = CreateAnchoredPanel(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeftPos, size, bgColor, solidSprite);

        GameObject fill = CreateStretchPanel("Fill", bg.transform, fillColor, solidSprite, false);
        fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        fillImg.type = UnityEngine.UI.Image.Type.Filled;
        fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        fillImg.fillAmount = 1f;

        AddCrispBorder(bg, Palette.SlateStone, 1.5f, solidSprite);
    }

    private static void CreateStyledButton(
        string name,
        Transform parent,
        string label,
        Vector2 topCenterPos,
        Vector2 size,
        Color bgColor,
        Color textColor,
        Sprite solidSprite,
        TMP_FontAsset font,
        UnityAction onClickAction)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = topCenterPos;
        rt.sizeDelta = size;

        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.sprite = solidSprite;
        img.color = bgColor;
        img.raycastTarget = true;
        AddCrispBorder(go, Palette.BoneParchment, 2f, solidSprite);

        UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        UnityEventTools.AddPersistentListener(btn.onClick, onClickAction);

        CreateTmpLabel("Label", go.transform, label, 20, textColor, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), font, true, FontStyles.Bold);
    }

    private static void CreateStyledIntButton(
        string name,
        Transform parent,
        string label,
        Vector2 topCenterPos,
        Vector2 size,
        Color bgColor,
        Color textColor,
        Sprite solidSprite,
        TMP_FontAsset font,
        UnityAction<int> onClickAction,
        int arg)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = topCenterPos;
        rt.sizeDelta = size;

        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.sprite = solidSprite;
        img.color = bgColor;
        img.raycastTarget = true;
        AddCrispBorder(go, Palette.BoneParchment, 2f, solidSprite);

        UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        UnityEventTools.AddIntPersistentListener(btn.onClick, onClickAction, arg);

        CreateTmpLabel("Label", go.transform, label, 18, textColor, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), font, true, FontStyles.Bold);
    }

    private static UnityEngine.UI.Slider CreateStyledSlider(
        string name,
        Transform parent,
        Vector2 topLeftPos,
        Vector2 size,
        Color fillColor,
        Sprite solidSprite)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        RectTransform rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeftPos;
        rt.sizeDelta = size;

        GameObject bg = CreateStretchPanel("Background", root.transform, Palette.VoidInk, solidSprite, true);
        AddCrispBorder(bg, Palette.SlateStone, 1.5f, solidSprite);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(root.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(4f, 4f);
        faRt.offsetMax = new Vector2(-4f, -4f);

        GameObject fill = CreateStretchPanel("Fill", fillArea.transform, fillColor, solidSprite, false);

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(root.transform, false);
        RectTransform haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f);
        haRt.offsetMax = new Vector2(-10f, 0f);

        GameObject handle = CreateAnchoredPanel("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 34f), Palette.BoneParchment, solidSprite);
        UnityEngine.UI.Image handleImg = handle.GetComponent<UnityEngine.UI.Image>();
        handleImg.raycastTarget = true;
        AddCrispBorder(handle, Palette.VoidInk, 1.5f, solidSprite);

        UnityEngine.UI.Slider slider = root.AddComponent<UnityEngine.UI.Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.7f;
        return slider;
    }

    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
