using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class KnifeSkinData
{
    public string skinName;
    public int price;
    public Sprite bladeSprite;
    public Color accentColor = Color.white;
}

public class KnifeSkinShopUI : MonoBehaviour
{
    [Header("Shop References")]
    public Transform gridContainer;
    public GameObject skinItemPrefab;
    public TextMeshProUGUI coinsBalanceText;

    [Header("Theme Colors")]
    public Color equippedColor = new Color(0f, 0.95f, 1f, 1f);
    public Color unlockedColor = new Color(0.15f, 0.35f, 0.45f, 1f);
    public Color affordableColor = new Color(1f, 0.8f, 0.1f, 1f);
    public Color lockedColor = new Color(0.25f, 0.28f, 0.35f, 0.7f);

    private const string PREF_SHARDS = "TotalShards";
    private const string PREF_EQUIPPED_SKIN = "EquippedSkin";

    private void OnEnable()
    {
        BuildShopGrid();
    }

    public void BuildShopGrid()
    {
        if (gridContainer == null || skinItemPrefab == null) return;
        if (GameManager.Instance == null || GameManager.Instance.allSkins == null) return;

        foreach (Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }

        int coins = PlayerPrefs.GetInt(PREF_SHARDS, 0);
        int equippedIndex = PlayerPrefs.GetInt(PREF_EQUIPPED_SKIN, 0);

        if (coinsBalanceText != null)
        {
            coinsBalanceText.text = $"COINS: {coins}";
        }

        KnifeSkinData[] skins = GameManager.Instance.allSkins;
        for (int i = 0; i < skins.Length; i++)
        {
            int index = i;
            KnifeSkinData skin = skins[i];
            bool isUnlocked = (i == 0) || PlayerPrefs.GetInt($"SkinUnlocked_{i}", 0) == 1;
            bool isEquipped = (i == equippedIndex);

            GameObject card = Instantiate(skinItemPrefab, gridContainer);

            // Preview image
            Transform previewTr = card.transform.Find("Preview");
            if (previewTr != null)
            {
                Image previewImg = previewTr.GetComponent<Image>();
                if (previewImg != null && skin.bladeSprite != null)
                {
                    previewImg.sprite = skin.bladeSprite;
                    previewImg.preserveAspect = true;
                }
            }

            // Skin name
            Transform nameTr = card.transform.Find("SkinName");
            if (nameTr != null)
            {
                TextMeshProUGUI nameTmp = nameTr.GetComponent<TextMeshProUGUI>();
                if (nameTmp != null) nameTmp.text = skin.skinName;
            }

            // Action button
            Transform btnTr = card.transform.Find("ActionBtn");
            if (btnTr != null)
            {
                Button btn = btnTr.GetComponent<Button>();
                Image btnImg = btnTr.GetComponent<Image>();
                TextMeshProUGUI btnTmp = btnTr.GetComponentInChildren<TextMeshProUGUI>();

                if (isEquipped)
                {
                    ColorBlock cb = btn.colors;
                    cb.disabledColor = Color.white;
                    btn.colors = cb;
                    btn.interactable = false;
                    if (btnImg != null) btnImg.color = equippedColor;
                    if (btnTmp != null)
                    {
                        btnTmp.text = "EQUIPPED";
                        btnTmp.color = new Color(0f, 0.95f, 1f, 1f); // Bright Cyber Blue
                    }
                }
                else if (isUnlocked)
                {
                    btn.interactable = true;
                    if (btnImg != null) btnImg.color = unlockedColor;
                    if (btnTmp != null)
                    {
                        btnTmp.text = "EQUIP";
                        btnTmp.color = new Color(0f, 0.95f, 1f, 1f); // Bright Cyber Blue
                    }
                    btn.onClick.AddListener(() => EquipSkin(index));
                }
                else
                {
                    bool canAfford = coins >= skin.price;
                    btn.interactable = canAfford;
                    if (btnImg != null) btnImg.color = canAfford ? affordableColor : lockedColor;
                    if (btnTmp != null)
                    {
                        btnTmp.text = $"{skin.price} COINS";
                        btnTmp.color = canAfford
                            ? new Color(1f, 0.85f, 0.2f, 1f)   // Bright Gold when affordable
                            : new Color(0.55f, 0.72f, 0.85f, 1f); // Readable Cyber Blue when locked
                    }
                    btn.onClick.AddListener(() => BuyAndEquipSkin(index, skin.price));
                }
            }
        }
    }

    private void EquipSkin(int index)
    {
        PlayerPrefs.SetInt(PREF_EQUIPPED_SKIN, index);
        PlayerPrefs.Save();
        BuildShopGrid();
    }

    private void BuyAndEquipSkin(int index, int price)
    {
        int coins = PlayerPrefs.GetInt(PREF_SHARDS, 0);
        if (coins < price) return;

        PlayerPrefs.SetInt(PREF_SHARDS, coins - price);
        PlayerPrefs.SetInt($"SkinUnlocked_{index}", 1);
        PlayerPrefs.SetInt(PREF_EQUIPPED_SKIN, index);
        PlayerPrefs.Save();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RefreshHUDFromShop();
        }
        BuildShopGrid();
    }
}
