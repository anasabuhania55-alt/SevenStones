using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StoreUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject storePanel;

    [Header("Currency Display")]
    public TextMeshProUGUI coinsText;

    [Header("Items")]
    public CosmeticItemData[] allItems;
    public Transform itemsGrid;
    public GameObject storeItemPrefab;

    void Start()
    {
        if (storePanel != null)
            storePanel.SetActive(false);
        UpdateCoinsUI();
    }

    public void OpenShop()
    {
        if (storePanel != null) storePanel.SetActive(true);
        UpdateCoinsUI();
        StartCoroutine(BuildShop());
    }

    public void CloseShop()
    {
        if (storePanel != null) storePanel.SetActive(false);
    }

    void UpdateCoinsUI()
    {
        if (coinsText != null && CurrencyManager.Instance != null)
            coinsText.text = CurrencyManager.Instance.GetCoins() + " Coins";
    }

    IEnumerator BuildShop()
    {
        foreach (Transform child in itemsGrid)
            Destroy(child.gameObject);

        yield return null;

        for (int i = 0; i < allItems.Length; i++)
        {
            if (allItems[i] == null) continue;
            GameObject card = Instantiate(storeItemPrefab, itemsGrid);
            SetupCard(card, allItems[i]);
        }
    }

    void SetupCard(GameObject card, CosmeticItemData item)
    {
        // صورة الشخصية من previewTexture
        RawImage rawImg = card.transform.Find("PreviewImage")?.GetComponent<RawImage>();
        if (rawImg != null && item.previewTexture != null)
            rawImg.texture = item.previewTexture;

        // اسم
        TextMeshProUGUI nameText = card.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        if (nameText != null) nameText.text = item.itemName;

        // زر
        Button btn = card.transform.Find("ActionButton")?.GetComponent<Button>();
        TextMeshProUGUI btnText = card.transform.Find("ActionButton/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (btn == null) return;

        btn.onClick.RemoveAllListeners();
        bool isOwned = item.isFree || (CosmeticsStore.Instance?.IsOwned(item.itemId) ?? false);
        bool isEquipped = CosmeticsStore.Instance?.IsEquipped(item.itemId) ?? false;

        if (isEquipped)
        {
            if (btnText != null) btnText.text = "Equipped";
            btn.interactable = false;
        }
        else if (isOwned)
        {
            if (btnText != null) btnText.text = "Equip";
            btn.interactable = true;
            btn.onClick.AddListener(() => {
                CosmeticsStore.Instance?.Equip(item.itemId);
                StartCoroutine(BuildShop());
            });
        }
        else
        {
            if (btnText != null) btnText.text = item.price + " Coins";
            btn.interactable = true;
            btn.onClick.AddListener(() => {
                if (CosmeticsStore.Instance != null && CosmeticsStore.Instance.Purchase(item))
                {
                    UpdateCoinsUI();
                    StartCoroutine(BuildShop());
                }
            });
        }
    }
}