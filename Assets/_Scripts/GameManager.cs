using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum GameState { Menu, Playing, Paused, StageClear, GameOver }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public GameState CurrentState { get; private set; } = GameState.Menu;

    [Header("20-Level Campaign Data")]
    public LevelData[] allLevels;
    public KnifeSkinData[] allSkins;
    public CyberCore cyberCore;
    public GameObject knifePrefab;
    public Transform spawnPoint;

    [Header("HUD & Panels")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI stageTitleText;
    public TextMeshProUGUI shardsText;
    public TextMeshProUGUI highScoreText;
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI stageClearTitle;
    public Transform ammoPanelContainer;
    public GameObject ammoIconPrefab;
    public GameObject mainMenuPanel;
    public GameObject levelSelectPanel;
    public GameObject shopPanel;
    public GameObject settingsPanel;
    public GameObject pausePanel;
    public GameObject stageClearPanel;
    public GameObject gameOverPanel;

    [Header("Overdrive & Menu Polish")]
    public Image overdriveFillImage;
    public TextMeshProUGUI overdriveStatusText;
    public TextMeshProUGUI menuModeBadgeText;
    public Image menuKnifeShowcase;

    private int currentLevelIndex = 0;
    private int knivesRemaining;
    private int totalStageKnives = 1;
    private int score;
    private KnifeProjectile readyKnife;

    // Endless Mode state
    private bool isEndlessMode = false;
    private int endlessWave = 1;
    private LevelData runtimeEndlessLevel;

    // Combo & Overdrive state
    private int comboCount = 0;
    private float comboTimer = 0f;
    private const float COMBO_WINDOW = 1.65f;
    private float overdriveCharge = 0f;
    private bool isOverdriveActive = false;
    private float overdriveTimer = 0f;
    private const float OVERDRIVE_DURATION = 5.0f;

    // Input guard + tap buffer
    private float inputCooldown = 0f;
    private bool requireRelease = false;
    private float bufferedTapTimer = 0f;
    private const float INPUT_COOLDOWN = 0.35f;

    private const string PREF_UNLOCKED_LEVEL = "UnlockedLevel";
    private const string PREF_SHARDS        = "TotalShards";
    private const string PREF_HIGH_SCORE    = "HighScore";

    // =========================================================
    // LIFECYCLE
    // =========================================================

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        UpdateGlobalHUD();
        RefreshMainMenuExtras();
        ShowPanel(mainMenuPanel);
    }

    private void Update()
    {
        if (inputCooldown > 0f)
            inputCooldown -= Time.unscaledDeltaTime;

        if (requireRelease)
        {
            if (!IsPointerHeld()) requireRelease = false;
            return;
        }

        if (CurrentState == GameState.Playing)
        {
            // Combo decay
            if (comboTimer > 0f)
            {
                comboTimer -= Time.deltaTime;
                if (comboTimer <= 0f) comboCount = 0;
            }

            // Overdrive active countdown
            if (isOverdriveActive)
            {
                overdriveTimer -= Time.unscaledDeltaTime;
                overdriveCharge = Mathf.Clamp01(overdriveTimer / OVERDRIVE_DURATION) * 100f;
                UpdateOverdriveHUD();
                if (overdriveTimer <= 0f)
                    EndOverdrive();
            }
        }

        if (inputCooldown > 0f || CurrentState != GameState.Playing)
            return;

        if (IsFireJustPressed())
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (readyKnife != null)
                FireReadyKnife();
            else
                bufferedTapTimer = 0.12f; // Buffer rapid tap until next knife spawns
        }

        if (bufferedTapTimer > 0f)
        {
            bufferedTapTimer -= Time.unscaledDeltaTime;
            if (readyKnife != null)
            {
                bufferedTapTimer = 0f;
                FireReadyKnife();
            }
        }
    }

    private bool IsPointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Pointer.current != null && Pointer.current.press.isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(0)) return true;
#endif
        return false;
    }

    private bool IsFireJustPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Pointer.current  != null && Pointer.current.press.wasPressedThisFrame)  return true;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) return true;
#endif
        return false;
    }

    private void EngageInputGuard()
    {
        inputCooldown    = INPUT_COOLDOWN;
        requireRelease   = IsPointerHeld();
        bufferedTapTimer = 0f;
    }

    private void FireReadyKnife()
    {
        if (readyKnife == null) return;
        KnifeProjectile fired = readyKnife;
        readyKnife = null;
        AudioManager.Instance?.PlayThrow();
        fired.Launch();
    }

    // =========================================================
    // LEVEL & ENDLESS MANAGEMENT
    // =========================================================

    public void StartLevel(int levelIndex)
    {
        isEndlessMode = false;
        if (allLevels == null || allLevels.Length == 0)
        {
            Debug.LogError("[GameManager] allLevels is empty!");
            return;
        }
        currentLevelIndex = Mathf.Clamp(levelIndex, 0, allLevels.Length - 1);
        BeginStageWithData(allLevels[currentLevelIndex], isEndless: false);
    }

    public void StartEndlessWave(int wave)
    {
        isEndlessMode = true;
        endlessWave = Mathf.Max(1, wave);

        if (runtimeEndlessLevel == null)
            runtimeEndlessLevel = ScriptableObject.CreateInstance<LevelData>();

        bool isBossWave = (endlessWave % 5 == 0);
        runtimeEndlessLevel.levelNumber = endlessWave;
        runtimeEndlessLevel.isBossLevel = isBossWave;
        runtimeEndlessLevel.sectorTitle = isBossWave ? $"ENDLESS BOSS {endlessWave:00}" : $"ENDLESS WAVE {endlessWave:00}";
        runtimeEndlessLevel.knivesRequired = Mathf.Min(13, 5 + (endlessWave / 2));
        runtimeEndlessLevel.preMountedObstacles = Mathf.Min(5, (endlessWave - 1) / 3);
        runtimeEndlessLevel.collectibleShards = isBossWave ? 3 : 2;
        runtimeEndlessLevel.rotationMode = isBossWave
            ? RotationMode.ErraticBoss
            : (RotationMode)(endlessWave % 3);
        float spd = Mathf.Min(210f, 80f + endlessWave * 7f);
        runtimeEndlessLevel.baseAngularSpeed = (endlessWave % 2 == 0) ? -spd : spd;
        runtimeEndlessLevel.coreAccentColor = isBossWave
            ? new Color(1f, 0.22f, 0.42f, 1f)
            : Color.white;

        BeginStageWithData(runtimeEndlessLevel, isEndless: true);
    }

    private void BeginStageWithData(LevelData data, bool isEndless)
    {
        StopAllCoroutines();
        ResetOverdriveAndCombo();
        Time.timeScale = 1f;

        KnifeProjectile[] leftoverKnives = FindObjectsByType<KnifeProjectile>(FindObjectsSortMode.None);
        foreach (var k in leftoverKnives) Destroy(k.gameObject);
        readyKnife = null;

        totalStageKnives = DifficultyManager.GetEffectiveKnifeCount(data.knivesRequired);
        knivesRemaining  = totalStageKnives;
        CurrentState     = GameState.Playing;

        EngageInputGuard();
        ShowPanel(null);

        cyberCore.ConfigureForLevel(data);

        if (stageTitleText != null)
        {
            if (isEndless)
                stageTitleText.text = data.isBossLevel ? $"ENDLESS BOSS {endlessWave:00}" : $"ENDLESS {endlessWave:00}";
            else
                stageTitleText.text = data.isBossLevel ? $"BOSS // LVL {data.levelNumber:00}" : $"STAGE {data.levelNumber:00}";
        }

        RefreshAmmoHUD();
        UpdateOverdriveHUD();
        SpawnReadyKnife();
    }

    private void SpawnReadyKnife()
    {
        if (knivesRemaining <= 0 || knifePrefab == null || spawnPoint == null) return;

        GameObject k = Instantiate(knifePrefab, spawnPoint.position, Quaternion.identity);

        int equipped = PlayerPrefs.GetInt("EquippedSkin", 0);
        if (allSkins != null && equipped >= 0 && equipped < allSkins.Length
            && allSkins[equipped].bladeSprite != null)
        {
            SpriteRenderer sr = k.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sprite = allSkins[equipped].bladeSprite;
        }

        readyKnife = k.GetComponent<KnifeProjectile>();
    }

    // =========================================================
    // OVERDRIVE & COMBO
    // =========================================================

    private void ResetOverdriveAndCombo()
    {
        comboCount = 0;
        comboTimer = 0f;
        overdriveCharge = 0f;
        isOverdriveActive = false;
        overdriveTimer = 0f;
        UpdateOverdriveHUD();
    }

    public void ChargeOverdrive(float amount)
    {
        if (isOverdriveActive || CurrentState != GameState.Playing) return;
        overdriveCharge = Mathf.Min(100f, overdriveCharge + amount);
        if (overdriveCharge >= 100f)
            ActivateOverdrive();
        else
            UpdateOverdriveHUD();
    }

    private void ActivateOverdrive()
    {
        isOverdriveActive = true;
        overdriveTimer = OVERDRIVE_DURATION;
        Time.timeScale = 0.68f;
        AudioManager.Instance?.PlayOverdrive();
        CyberVFX.Instance?.FlashScreen(new Color(0f, 0.95f, 1f, 0.25f), 0.25f);
        if (cyberCore != null)
            CyberVFX.Instance?.SpawnFloatingText(cyberCore.transform.position + Vector3.up * 1.4f, "OVERDRIVE // 2X!", new Color(0f, 1f, 0.9f, 1f), 0.65f);
        UpdateOverdriveHUD();
    }

    private void EndOverdrive()
    {
        isOverdriveActive = false;
        overdriveCharge = 0f;
        if (CurrentState == GameState.Playing)
            Time.timeScale = 1f;
        UpdateOverdriveHUD();
    }

    private void UpdateOverdriveHUD()
    {
        if (overdriveFillImage != null)
        {
            overdriveFillImage.fillAmount = Mathf.Clamp01(overdriveCharge / 100f);
            overdriveFillImage.color = isOverdriveActive
                ? new Color(1f, 0.84f, 0.1f, 1f)
                : new Color(0f, 0.95f, 1f, 1f);
        }
        if (overdriveStatusText != null)
        {
            overdriveStatusText.text = isOverdriveActive
                ? "OVERDRIVE // 2X"
                : $"OVERDRIVE {Mathf.RoundToInt(overdriveCharge)}%";
            overdriveStatusText.color = isOverdriveActive
                ? new Color(1f, 0.85f, 0.15f, 1f)
                : new Color(0.62f, 0.88f, 1f, 1f);
        }
    }

    // =========================================================
    // GAME EVENTS
    // =========================================================

    public void OnKnifeEmbedded()
    {
        if (CurrentState != GameState.Playing) return;

        // Rising hit pitch as knives approach completion
        int hitsDone = Mathf.Max(1, totalStageKnives - knivesRemaining + 1);
        float pitch = 0.95f + 0.42f * ((float)hitsDone / Mathf.Max(1, totalStageKnives));
        AudioManager.Instance?.PlayEmbed(pitch);

        knivesRemaining--;

        // Combo tracking
        comboCount++;
        comboTimer = COMBO_WINDOW;
        int comboMult = comboCount >= 6 ? 3 : (comboCount >= 3 ? 2 : 1);
        int overdriveMult = isOverdriveActive ? 2 : 1;

        int gained = DifficultyManager.GetEffectiveScorePerHit(10) * comboMult * overdriveMult;
        score += gained;

        if (isOverdriveActive)
            AddShards(1, playCoinSound: false);
        else
            ChargeOverdrive(20f);

        int high = PlayerPrefs.GetInt(PREF_HIGH_SCORE, 0);
        if (score > high) PlayerPrefs.SetInt(PREF_HIGH_SCORE, score);

        // Juicy sparks, shake & popups
        if (cyberCore != null)
        {
            Vector3 impactPos = cyberCore.transform.position + Vector3.down * 1.45f;
            Color sparkCol = GetEquippedAccentColor();
            CyberVFX.Instance?.SpawnHitSparks(impactPos, sparkCol, 12);
            CyberVFX.Instance?.ShakeCamera(0.055f, 0.08f);

            string pop = comboMult > 1 ? $"+{gained} (x{comboMult})" : $"+{gained}";
            CyberVFX.Instance?.SpawnFloatingText(impactPos + Vector3.down * 0.25f, pop, sparkCol, 0.46f);

            float stress = 1f - ((float)knivesRemaining / Mathf.Max(1, totalStageKnives));
            cyberCore.SetStressLevel(stress);

            MissionManager.RecordHit(cyberCore.transform.position);
        }

        UpdateGlobalHUD();
        RefreshAmmoHUD();

        if (knivesRemaining <= 0)
            CompleteStage();
        else
            SpawnReadyKnife();
    }

    public void OnKnifeDeflected()
    {
        if (CurrentState != GameState.Playing) return;

        Time.timeScale = 1f;
        isOverdriveActive = false;
        AudioManager.Instance?.PlayDeflect();
        AudioManager.Instance?.TriggerVibrate();
        CyberVFX.Instance?.ShakeCamera(0.24f, 0.30f);
        CyberVFX.Instance?.FlashScreen(new Color(1f, 0.12f, 0.32f, 0.38f), 0.25f);

        CurrentState = GameState.GameOver;

        if (finalScoreText != null)
            finalScoreText.text = $"SCORE: {score}";

        StartCoroutine(ShowPanelDelayed(gameOverPanel, 0.55f));
    }

    private void CompleteStage()
    {
        Time.timeScale = 1f;
        isOverdriveActive = false;
        CurrentState = GameState.StageClear;

        AudioManager.Instance?.PlayShatter();
        AudioManager.Instance?.TriggerVibrate();
        CyberVFX.Instance?.ShakeCamera(0.32f, 0.38f);
        CyberVFX.Instance?.FlashScreen(new Color(0.2f, 1f, 0.9f, 0.35f), 0.30f);

        if (cyberCore != null)
        {
            cyberCore.ShatterCore();
            if (!isEndlessMode)
                MissionManager.RecordStageCleared(allLevels[currentLevelIndex].levelNumber, cyberCore.transform.position);
        }

        if (isEndlessMode)
        {
            if (stageClearTitle != null)
                stageClearTitle.text = $"WAVE {endlessWave:00} CLEARED";
        }
        else
        {
            LevelData completed = allLevels[currentLevelIndex];
            int unlocked = PlayerPrefs.GetInt(PREF_UNLOCKED_LEVEL, 1);
            if (completed.levelNumber >= unlocked && completed.levelNumber < allLevels.Length)
                PlayerPrefs.SetInt(PREF_UNLOCKED_LEVEL, completed.levelNumber + 1);

            if (stageClearTitle != null)
                stageClearTitle.text = currentLevelIndex >= allLevels.Length - 1
                    ? "CAMPAIGN COMPLETE!"
                    : $"SECTOR {completed.levelNumber:00} CLEARED";
        }

        StartCoroutine(ShowPanelDelayed(stageClearPanel, 0.85f));
    }

    private IEnumerator ShowPanelDelayed(GameObject panel, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        ShowPanel(panel);
    }

    public void AddShards(int amount, bool playCoinSound = true)
    {
        if (playCoinSound) AudioManager.Instance?.PlayCoin();
        int total = PlayerPrefs.GetInt(PREF_SHARDS, 0) + amount;
        PlayerPrefs.SetInt(PREF_SHARDS, total);
        PlayerPrefs.Save();
        UpdateGlobalHUD();
    }

    // =========================================================
    // HUD & MENU EXTRAS
    // =========================================================

    private Color GetEquippedAccentColor()
    {
        int equipped = PlayerPrefs.GetInt("EquippedSkin", 0);
        if (allSkins != null && equipped >= 0 && equipped < allSkins.Length)
            return allSkins[equipped].accentColor;
        return new Color(0f, 0.95f, 1f, 1f);
    }

    private void RefreshAmmoHUD()
    {
        if (ammoPanelContainer == null || ammoIconPrefab == null) return;

        foreach (Transform child in ammoPanelContainer) Destroy(child.gameObject);

        Color  iconColor  = new Color(0f, 0.95f, 1f, 1f);
        Sprite iconSprite = null;
        int    equipped   = PlayerPrefs.GetInt("EquippedSkin", 0);
        if (allSkins != null && equipped >= 0 && equipped < allSkins.Length)
        {
            iconColor  = allSkins[equipped].accentColor;
            iconSprite = allSkins[equipped].bladeSprite;
        }

        for (int i = 0; i < knivesRemaining; i++)
        {
            GameObject icon = Instantiate(ammoIconPrefab, ammoPanelContainer);
            Transform artTr = icon.transform.Find("KnifeArt");
            Image img = artTr != null ? artTr.GetComponent<Image>() : icon.GetComponent<Image>();
            if (img != null)
            {
                if (iconSprite != null)
                {
                    img.sprite = iconSprite;
                    // Full-color skin artwork renders purest at Color.white
                    img.color = Color.white;
                }
                else
                {
                    img.color = iconColor;
                }
                img.preserveAspect = true;
            }
        }
    }

    private void UpdateGlobalHUD()
    {
        if (scoreText  != null) scoreText.text  = $"{score}";
        if (shardsText != null) shardsText.text = $"{PlayerPrefs.GetInt(PREF_SHARDS, 0)}";
        if (highScoreText != null) highScoreText.text = $"HIGH: {PlayerPrefs.GetInt(PREF_HIGH_SCORE, 0)}";
    }

    public void RefreshMainMenuExtras()
    {
        if (menuModeBadgeText != null)
        {
            menuModeBadgeText.text  = $"MODE : {DifficultyManager.GetDisplayName()}";
            menuModeBadgeText.color = DifficultyManager.GetThemeColor();
        }

        if (menuKnifeShowcase != null && allSkins != null && allSkins.Length > 0)
        {
            int equipped = Mathf.Clamp(PlayerPrefs.GetInt("EquippedSkin", 0), 0, allSkins.Length - 1);
            if (allSkins[equipped].bladeSprite != null)
            {
                menuKnifeShowcase.sprite = allSkins[equipped].bladeSprite;
                menuKnifeShowcase.preserveAspect = true;
            }
        }
    }

    public void RefreshHUDFromShop()
    {
        UpdateGlobalHUD();
        RefreshMainMenuExtras();
    }

    // =========================================================
    // PANELS
    // =========================================================

    public void ShowPanel(GameObject panel)
    {
        if (mainMenuPanel    != null) mainMenuPanel.SetActive(panel    == mainMenuPanel);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(panel == levelSelectPanel);
        if (shopPanel        != null) shopPanel.SetActive(panel        == shopPanel);
        if (settingsPanel    != null) settingsPanel.SetActive(panel    == settingsPanel);
        if (pausePanel       != null) pausePanel.SetActive(panel       == pausePanel);
        if (stageClearPanel  != null) stageClearPanel.SetActive(panel  == stageClearPanel);
        if (gameOverPanel    != null) gameOverPanel.SetActive(panel    == gameOverPanel);

        if (panel == mainMenuPanel)
        {
            Time.timeScale = 1f;
            isOverdriveActive = false;
            CurrentState = GameState.Menu;
            UpdateGlobalHUD();
            RefreshMainMenuExtras();
        }
    }

    // =========================================================
    // BUTTON CALLBACKS
    // =========================================================

    public void OnPlayButton()
    {
        score = 0;
        UpdateGlobalHUD();
        int unlocked = PlayerPrefs.GetInt(PREF_UNLOCKED_LEVEL, 1);
        StartLevel(unlocked - 1);
    }

    public void OnEndlessButton()
    {
        score = 0;
        UpdateGlobalHUD();
        StartEndlessWave(1);
    }

    public void OnRetryLevelButton()
    {
        score = 0;
        UpdateGlobalHUD();
        if (isEndlessMode)
            StartEndlessWave(1);
        else
            StartLevel(currentLevelIndex);
    }

    public void OnNextLevelButton()
    {
        if (isEndlessMode)
            StartEndlessWave(endlessWave + 1);
        else if (currentLevelIndex + 1 < allLevels.Length)
            StartLevel(currentLevelIndex + 1);
        else
            ShowPanel(levelSelectPanel);
    }

    public void OnOpenLevelSelectButton() => ShowPanel(levelSelectPanel);
    public void OnOpenShopButton()        => ShowPanel(shopPanel);
    public void OnOpenSettingsButton()    => ShowPanel(settingsPanel);
    public void OnMainMenuButton()        => ShowPanel(mainMenuPanel);

    public void OnPauseButton()
    {
        if (CurrentState != GameState.Playing) return;
        CurrentState = GameState.Paused;
        Time.timeScale = 0f;
        ShowPanel(pausePanel);
    }

    public void OnResumeButton()
    {
        if (CurrentState != GameState.Paused) return;
        Time.timeScale = isOverdriveActive ? 0.68f : 1f;
        CurrentState = GameState.Playing;
        EngageInputGuard();
        ShowPanel(null);
    }
}
