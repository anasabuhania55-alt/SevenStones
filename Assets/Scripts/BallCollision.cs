using UnityEngine;

public class BallCollision : MonoBehaviour
{
    private Rigidbody rb;

    [Header("الفرملة")]
    public float brakeDelay = 0.4f;
    public float brakeDrag = 4f;
    public float stopThreshold = 0.4f;

    private float timer = 0f;
    private bool thrown = false;
    private bool hasHit = false;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
void OnEnable()
{
    timer = 0f;
    thrown = false;
    hasHit = false;  // ← أضف هذا
    if (rb != null) rb.linearDamping = 0f;
}


    void FixedUpdate()
    {
        if (rb == null || rb.isKinematic) return;

        timer += Time.fixedDeltaTime;

        if (timer >= brakeDelay)
        {
            thrown = true;
            rb.linearDamping = brakeDrag;
            rb.angularDamping = brakeDrag;

            if (rb.linearVelocity.magnitude < stopThreshold)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

   private void OnCollisionEnter(Collision collision)
{
    if (hasHit) return;  // ← أضف هذا
    if (GameManager.Instance == null) return;
    if (GameManager.Instance.currentState != GameState.ActionPhase) return;
        // ✅ Player Builder
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController pc = collision.gameObject.GetComponent<PlayerController>();
            if (pc != null && pc.currentRole == GameRole.Builder)
            {
                Debug.Log("Ball hit PLAYER - Eliminating!");
                pc.EliminatePlayer();
            }
        }

        // ✅ Builder NPC
        if (collision.gameObject.CompareTag("Builder"))
        {
            BuilderNPC builder = collision.gameObject.GetComponent<BuilderNPC>();
            if (builder != null && !builder.isEliminated)
            {
                builder.isEliminated = true;
                Debug.Log("Builder NPC eliminated: " + collision.gameObject.name);
                GameManager.Instance.OnBuilderEliminated(collision.gameObject);
                builder.StartCoroutine(builder.PlayDeathAndDisable());
            }
        }
    }
}