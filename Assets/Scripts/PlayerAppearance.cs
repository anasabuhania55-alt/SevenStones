using UnityEngine;

public class PlayerAppearance : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform skinHolder;
    [SerializeField] private PlayerController playerController;

    [Header("Default Skin")]
    [SerializeField] private GameObject defaultSkinPrefab; // اسحب character prefab هنا
    [SerializeField] private RuntimeAnimatorController defaultAnimatorController;

    void Start()
    {
        // جيب الـ Controller من الـ Child الحالي إذا موجود
        if (defaultAnimatorController == null)
        {
            Animator existing = skinHolder.GetComponentInChildren<Animator>();
            if (existing != null)
                defaultAnimatorController = existing.runtimeAnimatorController;
        }

        // جيب الـ Skin المحفوظ
        CosmeticsStore store = FindFirstObjectByType<CosmeticsStore>();
        CosmeticItemData equipped = store != null ? store.GetEquippedItem() : null;

        if (equipped != null && equipped.skinPrefab != null)
            ApplySkin(equipped.skinPrefab);
        else if (defaultSkinPrefab != null)
            ApplySkin(defaultSkinPrefab); // fallback للـ Default
    }

    public void ApplySkin(GameObject skinPrefab)
    {
        if (skinHolder == null || skinPrefab == null) return;

        foreach (Transform child in skinHolder)
            Destroy(child.gameObject);

        GameObject newSkin = Instantiate(skinPrefab, skinHolder);
        newSkin.transform.localPosition = Vector3.zero;
        newSkin.transform.localRotation = Quaternion.identity;
        newSkin.transform.localScale = Vector3.one;

        Animator newAnimator = newSkin.GetComponent<Animator>();
        if (newAnimator != null)
        {
            if (newAnimator.runtimeAnimatorController == null && defaultAnimatorController != null)
                newAnimator.runtimeAnimatorController = defaultAnimatorController;

            if (playerController != null)
                playerController.SetAnimator(newAnimator);
        }
    }
}