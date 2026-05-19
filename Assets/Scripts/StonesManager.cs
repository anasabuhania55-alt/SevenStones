using UnityEngine;

public class StonesManager : MonoBehaviour
{
    public static StonesManager Instance { get; private set; }

    [Header("Cameras & State")]
    public Camera mainCamera;
    public Camera buildCamera;
    public bool isBuildMode = false;

    [Header("Stones Setup")]
    public Transform[] stones;
    public float buildRadius = 5f;
    public Material ghostMaterial;

    [Header("Sound")]
    public AudioClip stonePlaceSound;
    private AudioSource audioSource;

    [HideInInspector] public Vector3[] initialPositions;
    [HideInInspector] public Quaternion[] initialRotations;
    [HideInInspector] public bool[] isPositionOccupied;

    public int builtStonesCount = 0;

    private void Awake()
    {
        Instance = this;

        // ✅ أضف AudioSource تلقائياً لو ما فيه
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Start()
    {
        initialPositions = new Vector3[stones.Length];
        initialRotations = new Quaternion[stones.Length];
        isPositionOccupied = new bool[stones.Length];

        for (int i = 0; i < stones.Length; i++)
        {
            initialPositions[i] = stones[i].position;
            initialRotations[i] = stones[i].rotation;
            isPositionOccupied[i] = true;

            Rigidbody rb = stones[i].GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }
        builtStonesCount = stones.Length;

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    public void UpdateMainCamera(Camera newCam)
    {
        mainCamera = newCam;
    }

    public void KnockStones()
    {
        builtStonesCount = 0;
        for (int i = 0; i < isPositionOccupied.Length; i++) isPositionOccupied[i] = false;

        foreach (Transform stone in stones)
        {
            Rigidbody rb = stone.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;

                Vector3 randomForce = new Vector3(
                    Random.Range(-3f, 3f),
                    Random.Range(2f, 4f),
                    Random.Range(-3f, 3f)
                );
                rb.AddForce(randomForce, ForceMode.Impulse);
            }

            Collider col = stone.GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }
    }

    public void ToggleBuildMode(Transform builderTransform)
    {
        if (builtStonesCount >= stones.Length) return;
        if (builderTransform != null && Vector3.Distance(builderTransform.position, initialPositions[0]) > buildRadius) return;

        isBuildMode = !isBuildMode;
        mainCamera.gameObject.SetActive(!isBuildMode);
        buildCamera.gameObject.SetActive(isBuildMode);
        Cursor.lockState = isBuildMode ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isBuildMode;
    }

    public int GetClosestEmptyPositionIndex(Vector3 currentStonePos, float snapDist)
    {
        int closestIndex = -1;
        float minDistance = snapDist;

        for (int i = 0; i < initialPositions.Length; i++)
        {
            if (isPositionOccupied[i]) continue;

            float dist = Vector3.Distance(currentStonePos, initialPositions[i]);
            if (dist < minDistance)
            {
                minDistance = dist;
                closestIndex = i;
            }
        }
        return closestIndex;
    }

    public int GetNextAvailablePositionIndex(Vector3 currentStonePos, float snapDist)
    {
        int nextIndex = builtStonesCount;

        if (nextIndex < initialPositions.Length)
        {
            float dist = Vector3.Distance(currentStonePos, initialPositions[nextIndex]);
            if (dist < snapDist)
                return nextIndex;
        }
        return -1;
    }

    public void PlaceStoneAt(Transform stone, int positionIndex)
    {
        builtStonesCount++;
        isPositionOccupied[positionIndex] = true;

        // ✅ شغّل الساوند فوق بعض بدون انتظار
        if (stonePlaceSound != null && audioSource != null)
            audioSource.PlayOneShot(stonePlaceSound);

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateStonesBuilt(builtStonesCount, stones.Length);

        Rigidbody rb = stone.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Collider col = stone.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        stone.position = initialPositions[positionIndex];
        stone.rotation = initialRotations[positionIndex];

        if (builtStonesCount >= stones.Length)
        {
            Invoke("FinishBuilding", 0.2f);
        }
    }

    private void FinishBuilding()
    {
        isBuildMode = false;
        buildCamera.gameObject.SetActive(false);
        mainCamera.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        GameManager.Instance.OnStonesRebuilt();
    }
}