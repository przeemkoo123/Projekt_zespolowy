using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Title,
    Playing,
    Paused,
    GameOver,
    Victory
}

[Serializable]
public class ShadowbladeSaveData
{
    public string checkpointId;
    public string checkpointName;
    public float posX;
    public float posY;
    public float posZ;
    public int level;
    public int xp;
    public int enemiesDefeated;
    public float playTime;
}

/// <summary>
/// Single owner of the game run state: Title -> Playing -> Paused / GameOver / Victory,
/// hit-stop coordination, checkpoint respawns, clean scene-reload restarts, and JSON saves.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    private static bool skipTitleOnNextLoad;

    public GameState State { get; private set; } = GameState.Title;
    public bool IsGamePaused => State != GameState.Playing || (UIManager.Instance != null && UIManager.Instance.IsCharacterSheetOpen);
    public float PlayTime { get; private set; }
    public int EnemiesDefeatedCount { get; private set; }
    public int ChestsOpenedCount { get; private set; }
    public int CheckpointsLitCount { get; private set; }
    public int LootCollectedCount { get; private set; }
    public int TotalChestsInWorld { get; private set; }
    public int TotalCheckpointsInWorld { get; private set; }
    public string ActiveCheckpointName { get; private set; } = "Polana Cienia";
    public Vector3 ActiveCheckpointPosition { get; private set; }

    public event Action<GameState> OnStateChanged;

    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private EnemyAI[] worldEnemies;

    private string saveFilePath;
    private Coroutine hitStopRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        saveFilePath = Path.Combine(Application.persistentDataPath, "shadowblade_save.json");
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (playerSpawnPoint != null)
        {
            ActiveCheckpointPosition = playerSpawnPoint.position;
        }
        else if (PlayerController.Instance != null)
        {
            ActiveCheckpointPosition = PlayerController.Instance.transform.position;
        }

        TotalChestsInWorld = FindObjectsByType<TreasureChest>().Length;
        TotalCheckpointsInWorld = FindObjectsByType<Checkpoint>().Length;

        if (skipTitleOnNextLoad)
        {
            skipTitleOnNextLoad = false;
            SetState(GameState.Playing);
            UIManager.Instance?.ShowTitleScreen(false);
            SoundManager.Instance?.SetPaused(false);
        }
        else
        {
            SetState(GameState.Title);
            UIManager.Instance?.ShowTitleScreen(true);
            SoundManager.Instance?.SetPaused(false);
        }
    }

    private void Update()
    {
        if (State == GameState.Title)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                StartGame();
            }
            return;
        }

        if (State == GameState.Playing && !(UIManager.Instance != null && UIManager.Instance.IsCharacterSheetOpen))
        {
            PlayTime += Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (UIManager.Instance != null && UIManager.Instance.IsCharacterSheetOpen)
            {
                UIManager.Instance.CloseCharacterSheet();
                Time.timeScale = 1f;
            }
            else if (State == GameState.Playing || State == GameState.Paused)
            {
                TogglePause();
            }
        }

        if (Input.GetKeyDown(KeyCode.C) && State == GameState.Playing)
        {
            UIManager.Instance?.ToggleCharacterSheet();
            if (UIManager.Instance != null)
            {
                Time.timeScale = UIManager.Instance.IsCharacterSheetOpen ? 0f : 1f;
            }
        }
    }

    public void StartGame()
    {
        if (State != GameState.Title) return;
        SoundManager.Instance?.PlaySound("ui_click");
        if (UIManager.Instance != null)
        {
            UIManager.Instance.TransitionWithFade(() =>
            {
                SetState(GameState.Playing);
                UIManager.Instance.ShowTitleScreen(false);
            });
        }
        else
        {
            SetState(GameState.Playing);
        }
    }

    public void TogglePause()
    {
        if (State != GameState.Playing && State != GameState.Paused) return;
        bool pausing = State == GameState.Playing;
        SetState(pausing ? GameState.Paused : GameState.Playing);
        Time.timeScale = pausing ? 0f : 1f;
        SoundManager.Instance?.PlaySound("ui_click");
        SoundManager.Instance?.SetPaused(pausing);
        UIManager.Instance?.ShowPauseMenu(pausing);
    }

    public void TriggerHitStop(float unscaledDuration = 0.055f)
    {
        if (State != GameState.Playing) return;
        if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
        hitStopRoutine = StartCoroutine(HitStopCoroutine(unscaledDuration));
    }

    private IEnumerator HitStopCoroutine(float duration)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        if (State == GameState.Playing && (UIManager.Instance == null || !UIManager.Instance.IsCharacterSheetOpen))
        {
            Time.timeScale = 1f;
        }
        hitStopRoutine = null;
    }

    public void OnEnemyDefeated(EnemyAI e) => EnemiesDefeatedCount++;
    public void OnChestOpened() => ChestsOpenedCount++;
    public void OnLootCollected() => LootCollectedCount++;

    public void OnPlayerDied()
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        if (hitStopRoutine != null) { StopCoroutine(hitStopRoutine); hitStopRoutine = null; }
        SetState(GameState.GameOver);
        Time.timeScale = 0f;
        SoundManager.Instance?.SetPaused(true);
        UIManager.Instance?.ShowGameOverMenu(true);
    }

    public void OnVictory()
    {
        if (State == GameState.Victory) return;
        if (hitStopRoutine != null) { StopCoroutine(hitStopRoutine); hitStopRoutine = null; }
        SetState(GameState.Victory);
        Time.timeScale = 0f;
        SoundManager.Instance?.SetPaused(true);
        UIManager.Instance?.ShowVictoryMenu(true);
    }

    public void RespawnAtCheckpoint()
    {
        SoundManager.Instance?.PlaySound("ui_click");
        if (hitStopRoutine != null) { StopCoroutine(hitStopRoutine); hitStopRoutine = null; }
        SetState(GameState.Playing);
        Time.timeScale = 1f;
        SoundManager.Instance?.SetPaused(false);

        if (worldEnemies != null)
        {
            foreach (var e in worldEnemies)
            {
                if (e != null) e.ResetEnemy();
            }
        }

        if (PlayerController.Instance != null)
        {
            Vector3 targetPos = ActiveCheckpointPosition;
            PlayerController.Instance.TeleportTo(targetPos);
            PlayerController.Instance.ClearAllTimers();
            PlayerController.Instance.FullHeal();
            CameraFollow.Instance?.SnapToTarget();
        }

        UIManager.Instance?.ShowGameOverMenu(false);
        UIManager.Instance?.HideBossHealth();
    }

    public void RestartGame()
    {
        SoundManager.Instance?.PlaySound("ui_click");
        skipTitleOnNextLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToTitle()
    {
        SoundManager.Instance?.PlaySound("ui_click");
        skipTitleOnNextLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        SoundManager.Instance?.PlaySound("ui_click");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SaveProgress(string cpId, string cpName)
    {
        Vector3 pos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : ActiveCheckpointPosition;
        SaveProgress(cpId, cpName, pos);
    }

    public void SaveProgress(string cpId, string cpName, Vector3 checkpointPosition)
    {
        ActiveCheckpointName = cpName;
        ActiveCheckpointPosition = checkpointPosition;
        CheckpointsLitCount++;

        var data = new ShadowbladeSaveData
        {
            checkpointId = cpId,
            checkpointName = cpName,
            posX = checkpointPosition.x,
            posY = checkpointPosition.y,
            posZ = checkpointPosition.z,
            level = CharacterProgression.Instance != null ? CharacterProgression.Instance.Level : 1,
            xp = CharacterProgression.Instance != null ? CharacterProgression.Instance.CurrentXP : 0,
            enemiesDefeated = EnemiesDefeatedCount,
            playTime = PlayTime
        };

        try
        {
            File.WriteAllText(saveFilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameManager] Save failed: {ex.Message}");
        }
    }

    public void SetSceneReferences(Transform spawnPoint, EnemyAI[] enemies)
    {
        playerSpawnPoint = spawnPoint;
        worldEnemies = enemies;
    }

    private void SetState(GameState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}
