using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls the Settings panel: separate SFX, Music, Vibrate, and Easy/Medium/Hard toggles.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    public Button soundToggleBtn;
    public TextMeshProUGUI soundToggleText;

    public Button musicToggleBtn;
    public TextMeshProUGUI musicToggleText;

    public Button vibrateToggleBtn;
    public TextMeshProUGUI vibrateToggleText;

    public Button difficultyToggleBtn;
    public TextMeshProUGUI difficultyToggleText;

    private static readonly Color ON_COLOR  = new Color(0f, 0.95f, 1f, 1f);
    private static readonly Color OFF_COLOR = new Color(1f, 0.25f, 0.42f, 1f);

    private void OnEnable()
    {
        RefreshUI();
    }

    public void OnToggleSound()
    {
        bool next = !AudioManager.IsSfxEnabled();
        AudioManager.SetSfxEnabled(next);
        if (next) AudioManager.Instance?.PlayButton();
        RefreshUI();
    }

    public void OnToggleMusic()
    {
        bool next = !AudioManager.IsMusicEnabled();
        AudioManager.SetMusicEnabled(next);
        AudioManager.Instance?.PlayButton();
        RefreshUI();
    }

    public void OnToggleVibrate()
    {
        bool next = !AudioManager.IsVibrateEnabled();
        AudioManager.SetVibrateEnabled(next);
        AudioManager.Instance?.PlayButton();
        if (next) AudioManager.Instance?.TriggerVibrate();
        RefreshUI();
    }

    public void OnCycleDifficulty()
    {
        DifficultyManager.CycleDifficulty();
        AudioManager.Instance?.PlayButton();
        RefreshUI();
        GameManager.Instance?.RefreshMainMenuExtras();
    }

    private void RefreshUI()
    {
        bool sfxOn     = AudioManager.IsSfxEnabled();
        bool musicOn   = AudioManager.IsMusicEnabled();
        bool vibrateOn = AudioManager.IsVibrateEnabled();

        ApplyToggleVisual(soundToggleBtn, soundToggleText, sfxOn ? "SFX : ON" : "SFX : OFF", sfxOn ? ON_COLOR : OFF_COLOR);
        ApplyToggleVisual(musicToggleBtn, musicToggleText, musicOn ? "MUSIC : ON" : "MUSIC : OFF", musicOn ? ON_COLOR : OFF_COLOR);
        ApplyToggleVisual(vibrateToggleBtn, vibrateToggleText, vibrateOn ? "VIBRATE : ON" : "VIBRATE : OFF", vibrateOn ? ON_COLOR : OFF_COLOR);

        Color diffCol = DifficultyManager.GetThemeColor();
        ApplyToggleVisual(difficultyToggleBtn, difficultyToggleText, $"MODE : {DifficultyManager.GetDisplayName()}", diffCol);
    }

    private void ApplyToggleVisual(Button btn, TextMeshProUGUI txt, string label, Color col)
    {
        if (txt != null)
        {
            txt.text = label;
            txt.color = col;
        }
        if (btn != null && btn.targetGraphic is Image img)
            img.color = col;
    }
}
