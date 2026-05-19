using System.Collections.Generic;
using UnityEngine;

public class CosmeticsStore : MonoBehaviour
{
    public static CosmeticsStore Instance;

    private HashSet<string> ownedItems = new HashSet<string>();
    private string equippedItemId = "Character"; // افتراض

    [Header("All Cosmetic Items")]
    public CosmeticItemData[] allCosmeticItems; // ← جديد

    [ContextMenu("Reset All Data")]
public void ResetAllData()
{
    PlayerPrefs.DeleteAll();
    PlayerPrefs.Save();
    Debug.Log("تم مسح الكوينز والمشتريات ✅");
}
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadData();
    }

    void LoadData()
    {
        // تحميل الايتمز المملوكة
        string saved = PlayerPrefs.GetString("OwnedItems", "skin_00");
        string[] ids = saved.Split(',');
        ownedItems.Clear();
        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id))
                ownedItems.Add(id);
        }

        // تحميل الايتم المجهّز
        equippedItemId = PlayerPrefs.GetString("EquippedItem", "skin_00");
    }

    void SaveData()
    {
        PlayerPrefs.SetString("OwnedItems", string.Join(",", ownedItems));
        PlayerPrefs.SetString("EquippedItem", equippedItemId);
        PlayerPrefs.Save();
    }

    public bool IsOwned(string itemId)
    {
        return ownedItems.Contains(itemId);
    }

    public bool IsEquipped(string itemId)
    {
        return equippedItemId == itemId;
    }

    public string GetEquippedItemId()
    {
        return equippedItemId;
    }

    public bool Purchase(CosmeticItemData item)
    {
        if (item == null) return false;
        if (IsOwned(item.itemId)) return false;
        if (CurrencyManager.Instance == null) return false;
        if (!CurrencyManager.Instance.SpendCoins(item.price)) return false;

        ownedItems.Add(item.itemId);
        SaveData();
        return true;
    }

    public void Equip(string itemId)
{
    if (!IsOwned(itemId)) return;
    equippedItemId = itemId;
    SaveData();

    PlayerAppearance pa = FindFirstObjectByType<PlayerAppearance>();
    if (pa != null)
    {
        foreach (var item in allCosmeticItems)
        {
            if (item != null && item.itemId == itemId)
            {
                pa.ApplySkin(item.skinPrefab);
                break;
            }
        }
    }
}

public CosmeticItemData GetEquippedItem()
{
    foreach (var item in allCosmeticItems)
        if (item != null && item.itemId == equippedItemId)
            return item;
    return null;
}

    public void GiveFreeItems(CosmeticItemData[] items)
    {
        foreach (var item in items)
        {
            if (item != null && item.isFree)
                ownedItems.Add(item.itemId);
        }
        SaveData();
    }
}