using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelSelectUI : MonoBehaviour
{
    public Transform gridContainer;
    public GameObject levelButtonPrefab;

    [Header("Theme Colors")]
    public Color standardColor = new Color(0f, 0.95f, 1f, 1f);    // Cyber Cyan
    public Color bossColor = new Color(1f, 0f, 0.33f, 1f);        // Boss Crimson
    public Color lockedColor = new Color(0.25f, 0.3f, 0.4f, 0.6f);

    private void OnEnable()
    {
        BuildLevelGrid();
    }

    public void BuildLevelGrid()
    {
        if (gridContainer == null || levelButtonPrefab == null) return;
        if (GameManager.Instance == null || GameManager.Instance.allLevels == null) return;

        foreach (Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }

        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 1);
        LevelData[] levels = GameManager.Instance.allLevels;

        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i] == null) continue;

            int levelIndex = i;
            int levelNum = levels[i].levelNumber;
            bool isUnlocked = levelNum <= unlockedLevel;
            bool isBoss = levels[i].isBossLevel;

            GameObject btnObj = Instantiate(levelButtonPrefab, gridContainer);
            Button btn = btnObj.GetComponent<Button>();
            Image bg = btnObj.GetComponent<Image>();
            TextMeshProUGUI label = btnObj.GetComponentInChildren<TextMeshProUGUI>();

            btn.interactable = isUnlocked;

            if (!isUnlocked)
            {
                if (bg != null) bg.color = lockedColor;
                if (label != null) label.text = $"LOCK\n{levelNum:00}";
            }
            else if (isBoss)
            {
                if (bg != null) bg.color = bossColor;
                if (label != null) label.text = $"BOSS\n{levelNum:00}";
            }
            else
            {
                if (bg != null) bg.color = standardColor;
                if (label != null) label.text = $"LVL\n{levelNum:00}";
            }

            btn.onClick.AddListener(() =>
            {
                GameManager.Instance.StartLevel(levelIndex);
            });
        }
    }
}
