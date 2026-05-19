using UnityEngine;

[CreateAssetMenu(fileName = "CosmeticItem", menuName = "Cosmetics/CosmeticItem")]
public class CosmeticItemData : ScriptableObject
{
    public string itemId;
    public string itemName;
    public int price;
    public bool isFree;
    public GameObject skinPrefab;
    public Texture2D previewTexture; // ← أضف هذا
}