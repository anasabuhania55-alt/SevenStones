using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class HunterNPC : MonoBehaviour
{
    private NavMeshAgent agent;
    private Transform target;
    private Animator animator;

    [Header("Appearance")]
    public GameObject[] skinPrefabs;
    public Vector3 skinScale = new Vector3(3.3f, 3.3f, 3.3f);
    public RuntimeAnimatorController defaultAnimatorController;

    [Header("Ball Management")]
    public GameObject ballInHand;
    private Rigidbody ballRb;
    private bool hasBall = true;
    private float timeSinceThrow = 0f;

    [Header("Targeting Settings")]
    public string builderTag = "Builder";
    public string playerTag = "Player";
    public float detectionRange = 40f;

    [Header("Attack Settings")]
    public Transform firePoint;
    public float throwForce = 28f;
    public float attackRate = 2f;
    public float delayAfterPickUp = 0.8f;
    private float nextAttackTime = 0f;

    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float stopDistance = 5f;
    public float pickUpDistance = 1.2f;

    [Header("Intro Delay")]
    public float introDelay = 2f;
    private float introTimer = 0f;
    private bool introWaiting = true;

    [Header("Sounds")]
    public AudioClip throwSound;
    public AudioClip pickupSound;
    private AudioSource audioSource;

    [HideInInspector] public bool isWaitingForIntro = true;

    void ApplyRandomSkin()
    {
        if (skinPrefabs == null || skinPrefabs.Length == 0) return;

        List<Transform> toDestroy = new List<Transform>();
        foreach (Transform child in transform)
        {
            if (child != firePoint && child.gameObject != ballInHand)
                toDestroy.Add(child);
        }
        foreach (Transform child in toDestroy)
            Destroy(child.gameObject);

        int randomIndex = Random.Range(0, skinPrefabs.Length);
        GameObject currentSkin = Instantiate(skinPrefabs[randomIndex], transform);
        currentSkin.transform.localPosition = new Vector3(0f, -0.949f, 0f);
        currentSkin.transform.localRotation = Quaternion.identity;
        currentSkin.transform.localScale = skinScale;

        animator = currentSkin.GetComponent<Animator>();
        if (animator != null && defaultAnimatorController != null)
            animator.runtimeAnimatorController = defaultAnimatorController;
    }

    void Start()
    {
        ApplyRandomSkin();

        agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.speed = moveSpeed;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        introWaiting = true;
        introTimer = 0f;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (ballInHand != null)
        {
            ballRb = ballInHand.GetComponent<Rigidbody>();
            ballInHand.SetActive(true);
            if (ballRb != null) ballRb.isKinematic = true;
        }
        else
        {
            Debug.LogError(gameObject.name + ": Ball In Hand غير مربوط!");
            hasBall = false;
        }
    }

    void Update()
    {
        if (isWaitingForIntro || GameManager.Instance == null) return;

        if (animator != null && agent != null)
            animator.SetBool("isRunning", agent.velocity.magnitude > 0.1f);

        if (GameManager.Instance.currentState == GameState.KnockingStones)
        {
            HandleKnockingStones();
            return;
        }

        if (GameManager.Instance.currentState != GameState.ActionPhase) return;

        if (hasBall)
        {
            HandleCombat();
            timeSinceThrow = 0f;
        }
        else
        {
            timeSinceThrow += Time.deltaTime;
            if (ballInHand != null) GoPickUpBall();
            else agent.isStopped = true;
        }
    }

    void HandleKnockingStones()
    {
        if (ballInHand == null || ballRb == null || firePoint == null) return;
        if (StonesManager.Instance == null || StonesManager.Instance.stones.Length == 0) return;

        Vector3 center = GetTowerCenter();

        if (introWaiting)
        {
            introTimer += Time.deltaTime;
            Vector3 dir = (center - transform.position).normalized;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)),
                Time.deltaTime * 3f);
            if (introTimer >= introDelay) introWaiting = false;
            return;
        }

        if (hasBall && Time.time >= nextAttackTime)
        {
            if (animator != null) animator.SetTrigger("Throw");
            if (throwSound != null && audioSource != null)
                audioSource.PlayOneShot(throwSound);

            hasBall = false;
            ballInHand.transform.SetParent(null);

            Collider ballCol = ballRb.GetComponent<Collider>();
            if (ballCol != null) ballCol.enabled = true;

            ballRb.isKinematic = false;
            ballRb.useGravity = true;

            Vector3 throwDir = (center - firePoint.position).normalized;
            if (throwDir.y < 0.15f) throwDir.y = 0.15f;
            throwDir = throwDir.normalized;

            ballRb.linearVelocity = Vector3.zero;
            ballRb.angularVelocity = Vector3.zero;
            ballRb.AddForce(throwDir * throwForce, ForceMode.Impulse);
            nextAttackTime = Time.time + attackRate;
        }
        else if (!hasBall)
        {
            timeSinceThrow += Time.deltaTime;
            GoPickUpBall();
        }
    }

    private Vector3 GetTowerCenter()
    {
        Vector3 center = Vector3.zero;
        foreach (Transform s in StonesManager.Instance.stones)
            center += s.position;
        return center / StonesManager.Instance.stones.Length;
    }

    void HandleCombat()
{
    if (target == null || !target.gameObject.activeSelf)
    {
        FindTarget();
    }
    else
    {
        BuilderNPC npc = target.GetComponent<BuilderNPC>();
        if (npc != null && npc.isEliminated)
            target = null;
    }

    if (target != null)
    {
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance <= stopDistance && Time.time >= nextAttackTime && ballInHand != null)
        {
            // وقف تماماً قبل الرمي
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            FaceTarget();
            ThrowBall();
        }
        else
        {
            agent.isStopped = false;
            agent.stoppingDistance = stopDistance;
            agent.SetDestination(target.position);
            FaceTarget();
        }
    }
    else
    {
        agent.isStopped = true;
    }
}

void ThrowBall()
{
    if (ballInHand == null || ballRb == null || target == null || firePoint == null) return;

    if (animator != null) animator.SetTrigger("Throw");
    if (throwSound != null && audioSource != null)
        audioSource.PlayOneShot(throwSound);

    hasBall = false;
    ballInHand.transform.SetParent(null);

    Collider ballCol = ballRb.GetComponent<Collider>();
    if (ballCol != null) ballCol.enabled = true;

    ballRb.isKinematic = false;
    ballRb.useGravity = true;
    ballRb.linearVelocity = Vector3.zero;
    ballRb.angularVelocity = Vector3.zero;

    // صوّب على صدر الهدف مباشرة
    Vector3 aimPos = new Vector3(target.position.x, firePoint.position.y, target.position.z);
Vector3 throwDir = (aimPos - firePoint.position).normalized;
ballRb.AddForce(throwDir * throwForce, ForceMode.Impulse);
    nextAttackTime = Time.time + attackRate;
}

    void FindTarget()
{
    GameObject[] builders = GameObject.FindGameObjectsWithTag(builderTag);
    GameObject player = GameObject.FindGameObjectWithTag(playerTag);

    List<GameObject> candidates = new List<GameObject>(builders);
    if (player != null && player.activeSelf)
    {
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null && pc.currentRole == GameRole.Builder)
            candidates.Add(player);
    }

    GameObject bestTarget = null;
    float bestScore = float.MinValue;

    foreach (GameObject candidate in candidates)
    {
        if (candidate == null || !candidate.activeSelf) continue;

        BuilderNPC npc = candidate.GetComponent<BuilderNPC>();
        if (npc != null && npc.isEliminated) continue;

        float dist = Vector3.Distance(transform.position, candidate.transform.position);
        if (dist > detectionRange) continue;

        float score = -dist; // الأقرب أولى

        // أولوية عالية للي قاعد يبني
        if (npc != null && npc.isDesignatedRebuilder)
            score += 100f;
        else if (npc != null)
            score += 30f;
        // البلايير بدون بونص — يجيه بس مو أولوية

        if (score > bestScore)
        {
            bestScore = score;
            bestTarget = candidate;
        }
    }

    target = bestTarget != null ? bestTarget.transform : null;
}

    

    void GoPickUpBall()
    {
        if (ballInHand == null) return;

        agent.isStopped = false;
        agent.stoppingDistance = 0.5f;
        agent.SetDestination(ballInHand.transform.position);

        if (timeSinceThrow > 1.0f &&
            Vector3.Distance(transform.position, ballInHand.transform.position) < pickUpDistance)
            PickUp();
    }

    void PickUp()
    {
        if (ballInHand == null || ballRb == null || firePoint == null) return;

        hasBall = true;
        ballRb.isKinematic = true;
        ballRb.useGravity = false;
        ballRb.linearVelocity = Vector3.zero;
        ballRb.angularVelocity = Vector3.zero;
        ballRb.GetComponent<Collider>().enabled = false;
        ballInHand.transform.SetParent(firePoint);
        ballInHand.transform.localPosition = Vector3.zero;
        ballInHand.transform.localRotation = Quaternion.identity;
        nextAttackTime = Time.time + delayAfterPickUp;

        if (pickupSound != null && audioSource != null)
            audioSource.PlayOneShot(pickupSound);
    }

    void FaceTarget()
    {
        if (target == null) return;
        Vector3 direction = (target.position - transform.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
    }

    public void IntroSmash(Transform towerTarget)
    {
        isWaitingForIntro = false;
    }
}