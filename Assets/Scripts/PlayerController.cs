using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 6f;
    public float rotationSpeed = 10f;
    private float gravity = -9.81f;
    private Vector3 velocity;

    private CharacterController controller;
    public Transform cameraTransform;

    [Header("Role Settings")]
    public GameRole currentRole;

    [Header("Throwing Mechanics")]
    public Rigidbody ballRigidbody;
    public Transform throwPoint;
    public float throwForce = 25f;
    public float pickupRange = 2.5f;

    [Header("Animation")]
    public Animator animator;

    [Header("Sounds")]
    public AudioClip throwSound;
    public AudioClip pickupSound;
    public AudioClip dieSound;
    private AudioSource audioSource;

    private bool hasBall = false;
    private bool isEliminated = false;
    private Coroutine resetBallCoroutine;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isEliminated) return;
        if (currentRole != GameRole.Builder) return;
        if (GameManager.Instance.currentState != GameState.ActionPhase) return;
        if (hit.gameObject.CompareTag("Ball") || hit.gameObject.CompareTag("PlayerBall"))
            EliminatePlayer();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (animator != null)
            Debug.Log("Animator Found ✅");
        else
            Debug.LogWarning("Animator NULL ❌");
    }

    void Update()
    {
        HandleMovement();
        HandleActions();
    }

    void HandleMovement()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.currentState == GameState.KnockingStones)
        {
            velocity.y = -2f;
            controller.Move(velocity * Time.deltaTime);
            if (animator != null) animator.SetBool("isRunning", false);
            return;
        }

        if (cameraTransform == null) return;

        float cameraYaw = cameraTransform.eulerAngles.y;
        transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 moveDir = (transform.forward * vertical + transform.right * horizontal).normalized;
        bool isMoving = moveDir.magnitude >= 0.1f;

        if (animator != null)
            animator.SetBool("isRunning", isMoving);

        if (isMoving)
            controller.Move(moveDir * moveSpeed * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void HandleActions()
    {
        if (currentRole == GameRole.Hunter)
        {
            if (hasBall)
            {
                if ((GameManager.Instance.currentState == GameState.KnockingStones ||
                     GameManager.Instance.currentState == GameState.ActionPhase) &&
                    (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)))
                {
                    ThrowBall();
                }
            }
            else
            {
                if (ballRigidbody != null &&
                    GameManager.Instance.currentState == GameState.ActionPhase)
                {
                    float distanceToBall = Vector3.Distance(transform.position, ballRigidbody.transform.position);
                    if (distanceToBall <= pickupRange && Input.GetKeyDown(KeyCode.E))
                        EquipBall();
                }
            }
        }
        else if (currentRole == GameRole.Builder)
        {
            if (GameManager.Instance.currentState == GameState.ActionPhase && Input.GetKeyDown(KeyCode.E))
                TryBuildStone();
        }
    }

    public void SetRole(GameRole newRole)
    {
        currentRole = newRole;
        isEliminated = false;
        Debug.Log("Player is now: " + currentRole);

        if (currentRole == GameRole.Hunter)
        {
            if (ballRigidbody != null)
                ballRigidbody.gameObject.SetActive(true);
            EquipBall();
        }
        else if (currentRole == GameRole.Builder)
        {
            hasBall = false;
            if (ballRigidbody != null)
                ballRigidbody.gameObject.SetActive(false);
        }
    }

    public void EquipBall()
    {
        if (ballRigidbody == null || throwPoint == null) return;
        hasBall = true;
        ballRigidbody.isKinematic = true;
        ballRigidbody.linearVelocity = Vector3.zero;
        ballRigidbody.angularVelocity = Vector3.zero;
        ballRigidbody.GetComponent<Collider>().enabled = false;
        ballRigidbody.transform.position = throwPoint.position;
        ballRigidbody.transform.SetParent(throwPoint);

        if (pickupSound != null && audioSource != null)
            audioSource.PlayOneShot(pickupSound);

        Debug.Log("Ball Equipped!");
    }

    void ThrowBall()
    {
        if (!hasBall || currentRole != GameRole.Hunter || ballRigidbody == null) return;

        if (animator != null) animator.SetTrigger("Throw");

        if (throwSound != null && audioSource != null)
            audioSource.PlayOneShot(throwSound);

        ballRigidbody.transform.SetParent(null);
        ballRigidbody.isKinematic = false;
        ballRigidbody.GetComponent<Collider>().enabled = true;

        Vector3 camForward = cameraTransform.forward;
        camForward.y = 0.1f;
        camForward = camForward.normalized;

        ballRigidbody.linearVelocity = Vector3.zero;
        ballRigidbody.angularVelocity = Vector3.zero;
        ballRigidbody.AddForce(camForward * throwForce, ForceMode.Impulse);

        hasBall = false;

        if (resetBallCoroutine != null) StopCoroutine(resetBallCoroutine);
        resetBallCoroutine = StartCoroutine(ResetBallIfMissed(3f));
    }

    IEnumerator ResetBallIfMissed(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        if (GameManager.Instance != null &&
            GameManager.Instance.currentState == GameState.KnockingStones)
        {
            Debug.Log("ما أصبت الحجار! جرب مرة ثانية...");
            EquipBall();
        }
    }

    void TryBuildStone()
    {
        if (StonesManager.Instance == null) return;
        if (StonesManager.Instance.builtStonesCount >= StonesManager.Instance.stones.Length)
        {
            Debug.Log("كل الحجار ركبوا!");
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.isSomeoneBuilding)
        {
            Debug.Log("في حد ثاني قاعد يبني، انتظر!");
            return;
        }

        StonesManager.Instance.ToggleBuildMode(transform);
    }

    public void EliminatePlayer()
    {
        if (isEliminated) return;
        isEliminated = true;
        Debug.Log("Player eliminated!");

        if (dieSound != null && audioSource != null)
            audioSource.PlayOneShot(dieSound);

        if (animator != null) animator.SetTrigger("Die");

        GameManager.Instance.OnBuilderEliminated(gameObject);
        StartCoroutine(DisableAfterDeath());
    }

    public void SetAnimator(Animator newAnimator)
    {
        animator = newAnimator;
    }

    IEnumerator DisableAfterDeath()
    {
        yield return new WaitForSeconds(1f);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowEliminatedScreen();
        yield return new WaitForSeconds(0.1f);
        gameObject.SetActive(false);
    }
}