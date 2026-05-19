using UnityEngine;
using UnityEngine.UI;

public class AutoPreviewSetup : MonoBehaviour
{
    [Header("المعطيات")]
    public CosmeticItemData[] allItems; // نفس الـ 6 items
    public RawImage[] previewImages;    // 6 RawImage في الكارتات

    [Header("إعدادات الكاميرا")]
    public Vector3 previewAreaOrigin = new Vector3(1000f, 0f, 0f);
    public Vector3 characterOffset = new Vector3(3f, 0f, 0f);
    public Vector3 cameraLocalPos = new Vector3(0f, 1.2f, -2.5f);
    public int textureSize = 256;

    private GameObject[] spawnedChars;
    private Camera[] previewCams;
    private RenderTexture[] renderTextures;

    void Start()
    {
        GeneratePreviews();
    }

    public void GeneratePreviews()
    {
        CleanUp();

        int count = Mathf.Min(allItems.Length, previewImages.Length);
        spawnedChars  = new GameObject[count];
        previewCams   = new Camera[count];
        renderTextures = new RenderTexture[count];

        for (int i = 0; i < count; i++)
        {
            if (allItems[i] == null || allItems[i].skinPrefab == null) continue;

            // موقع كل شخصية في المنطقة البعيدة
            Vector3 charPos = previewAreaOrigin + characterOffset * i;

            // أنشئ الشخصية
            GameObject ch = Instantiate(allItems[i].skinPrefab, charPos, Quaternion.Euler(0, 180, 0));
            ch.name = "Preview_" + allItems[i].itemId;
            spawnedChars[i] = ch;

            // أنشئ كاميرا تصوّرها
            GameObject camObj = new GameObject("PreviewCam_" + i);
            Vector3 camPos = charPos + cameraLocalPos;
            camObj.transform.position = camPos;
            camObj.transform.LookAt(charPos + Vector3.up * 1f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0); // شفاف
            cam.fieldOfView = 40f;
            cam.cullingMask = LayerMask.GetMask("Default");
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            previewCams[i] = cam;

            // أنشئ RenderTexture
            RenderTexture rt = new RenderTexture(textureSize, textureSize, 16);
            rt.Create();
            cam.targetTexture = rt;
            renderTextures[i] = rt;

            // حط الصورة في الـ RawImage
            if (previewImages[i] != null)
                previewImages[i].texture = rt;
        }
    }

    void CleanUp()
    {
        if (spawnedChars != null)
            foreach (var ch in spawnedChars)
                if (ch != null) Destroy(ch);

        if (previewCams != null)
            foreach (var cam in previewCams)
                if (cam != null) Destroy(cam.gameObject);

        if (renderTextures != null)
            foreach (var rt in renderTextures)
                if (rt != null) rt.Release();
    }

    void OnDestroy() => CleanUp();
}