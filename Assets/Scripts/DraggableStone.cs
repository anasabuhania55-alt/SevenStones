using UnityEngine;

public class DraggableStone : MonoBehaviour
{
    private Vector3 mOffset;
    private float mZCoord;
    private Rigidbody rb;
    private Collider myCollider;
    private bool isPlaced = false; // عشان الحجر اللي ركب ما نرجع نمسكه

    public float snapDistance = 1.5f; // كبّرنا المسافة شوي عشان السهولة
    public float followSpeed = 20f; 

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        myCollider = GetComponent<Collider>();
    }

    void OnMouseDown()
    {
        // مسموح تمسك أي حجر بشرط نكون بوضع البناء والحجر لسا مش مركب مكان صح
        if (!StonesManager.Instance.isBuildMode || isPlaced) return;

        rb.isKinematic = true;
        if (myCollider != null) myCollider.enabled = false;

        mZCoord = StonesManager.Instance.buildCamera.WorldToScreenPoint(gameObject.transform.position).z;
        mOffset = gameObject.transform.position - GetMouseAsWorldPoint();
    }

    private Vector3 GetMouseAsWorldPoint()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = mZCoord;
        return StonesManager.Instance.buildCamera.ScreenToWorldPoint(mousePoint);
    }

    void OnMouseDrag()
    {
        if (!StonesManager.Instance.isBuildMode || isPlaced) return;
        
        Vector3 targetPos = GetMouseAsWorldPoint() + mOffset;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);
    }

void OnMouseUp()
    {
        if (!StonesManager.Instance.isBuildMode || isPlaced) return;

        // بنسأل المانجر: هل أنا قريب من المكان اللي عليه الدور من تحت؟
        int targetIndex = StonesManager.Instance.GetNextAvailablePositionIndex(transform.position, snapDistance);
        
        if (targetIndex != -1)
        {
            isPlaced = true;
            StonesManager.Instance.PlaceStoneAt(transform, targetIndex);
        }
        else
        {
            // إذا اللاعب حاول يحط الحجر فوق وهو لسا ما بنى القاعدة، برجع بيوقع
            if (myCollider != null) myCollider.enabled = true;
            rb.isKinematic = false;
            rb.useGravity = true;
            Debug.Log("لازم تبني الحجر اللي تحت أول!");
        }
    }
}