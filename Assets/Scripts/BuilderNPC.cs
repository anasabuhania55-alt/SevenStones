using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class BuilderNPC : MonoBehaviour
{
    private NavMeshAgent agent;
    private Transform hunterTransform;
    private bool isHit = false;
    private bool isBuilding = false;

    [Header("Appearance")]
    public GameObject[] skinPrefabs;
    public Vector3 skinScale = new Vector3(3.3f, 3.3f, 3.3f);

    [Header("NPC Logic Settings")]
    public float safetyDistance = 10f;
    public float detectionRange = 30f;
    public float buildDistance = 2.5f;
    public float buildDelay = 1.5f;
    public float separationRadius = 6f;

    [Header("Sounds")]
    public AudioClip dieSound;
    private AudioSource audioSource;

    [HideInInspector] public bool isDesignatedRebuilder = false;
    [HideInInspector] public bool isEliminated = false;

    private Animator animator;
    private float escapeAngleOffset;
    private float escapeUpdateTimer = 0f;
    private float escapeUpdateInterval = 2f;

    void ApplyRandomSkin()
    {
        if (skinPrefabs == null || skinPrefabs.Length == 0) return;

        foreach (Transform child in transform)
            Destroy(child.gameObject);

        int randomIndex = Random.Range(0, skinPrefabs.Length);
        GameObject currentSkin = Instantiate(skinPrefabs[randomIndex], transform);
        currentSkin.transform.localPosition = new Vector3(0f, -1.2f, 0f);
        currentSkin.transform.localRotation = Quaternion.identity;
        currentSkin.transform.localScale = skinScale;

        animator = currentSkin.GetComponent<Animator>();
    }

    void Start()
    {
        ApplyRandomSkin();

        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        escapeAngleOffset = Random.Range(-80f, 80f);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (agent != null && !agent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 5f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.currentState != GameState.ActionPhase)
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
                agent.isStopped = true;
            SetAnimatorState(false, false);
            return;
        }

        if (GameManager.Instance.currentHunter != null)
            hunterTransform = GameManager.Instance.currentHunter.transform;

        if (isHit || StonesManager.Instance == null || hunterTransform == null) return;
        if (!agent.isOnNavMesh) return;

        float distanceToHunter = Vector3.Distance(transform.position, hunterTransform.position);

        bool isMoving = agent.velocity.magnitude > 0.1f;
        SetAnimatorState(isMoving, isBuilding);

        escapeUpdateTimer += Time.deltaTime;
        if (escapeUpdateTimer >= escapeUpdateInterval)
        {
            escapeUpdateTimer = 0f;
            escapeAngleOffset = Random.Range(-80f, 80f);
        }

        if (isDesignatedRebuilder && distanceToHunter < safetyDistance)
        {
            isDesignatedRebuilder = false;
            AssignSafeRebuilder();
        }

        if (distanceToHunter < safetyDistance)
            EscapeFromHunter();
        else if (!isBuilding)
        {
            if (isDesignatedRebuilder)
                HandleBuildingLogic();
            else
                KeepRunning();
        }
    }

    void SetAnimatorState(bool running, bool building)
    {
        if (animator == null) return;
        animator.SetBool("isRunning", running && !building);
    }

    void AssignSafeRebuilder()
    {
        GameObject[] builders = GameObject.FindGameObjectsWithTag("Builder");
        GameObject safest = null;
        float maxDist = 0f;

        foreach (GameObject b in builders)
        {
            if (b == null || !b.activeSelf || b == gameObject) continue;
            BuilderNPC npc = b.GetComponent<BuilderNPC>();
            if (npc == null || npc.isEliminated || npc.isDesignatedRebuilder) continue;

            float distToHunter = hunterTransform != null
                ? Vector3.Distance(b.transform.position, hunterTransform.position)
                : float.MaxValue;

            if (distToHunter > maxDist)
            {
                maxDist = distToHunter;
                safest = b;
            }
        }

        if (safest != null)
        {
            safest.GetComponent<BuilderNPC>().isDesignatedRebuilder = true;
            Debug.Log("تحويل البناء إلى: " + safest.name);
        }
    }

    Vector3 GetSeparationVector()
    {
        Vector3 separation = Vector3.zero;
        GameObject[] builders = GameObject.FindGameObjectsWithTag("Builder");

        foreach (GameObject b in builders)
        {
            if (b == null || b == gameObject) continue;
            float dist = Vector3.Distance(transform.position, b.transform.position);
            if (dist < separationRadius && dist > 0f)
                separation += (transform.position - b.transform.position).normalized / dist;
        }

        return separation.normalized;
    }

    void EscapeFromHunter()
    {
        if (isBuilding)
        {
            StopAllCoroutines();
            isBuilding = false;
            if (GameManager.Instance != null)
                GameManager.Instance.isSomeoneBuilding = false;
        }

        agent.isStopped = false;

        Vector3 dirToHunter = transform.position - hunterTransform.position;
        Vector3 rotatedDir = Quaternion.Euler(0, escapeAngleOffset, 0) * dirToHunter.normalized;

        Vector3 separation = GetSeparationVector();
        Vector3 finalDir = (rotatedDir + separation * 0.6f).normalized;

        Vector3 runToPos = transform.position + finalDir * 8f;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(runToPos, out hit, 5f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    void KeepRunning()
    {
        agent.isStopped = false;

        Vector3 dirAway = transform.position - hunterTransform.position;
        Vector3 rotatedDir = Quaternion.Euler(0, escapeAngleOffset, 0) * dirAway.normalized;

        Vector3 separation = GetSeparationVector();
        Vector3 finalDir = (rotatedDir + separation * 0.4f).normalized;

        Vector3 runTarget = transform.position + finalDir * 5f;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(runTarget, out hit, 5f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    void HandleBuildingLogic()
    {
        if (StonesManager.Instance.builtStonesCount >= StonesManager.Instance.stones.Length)
        {
            agent.isStopped = true;
            return;
        }
        FindNextStone();
    }

    void FindNextStone()
    {
        // لو حد ثاني يبني وقف
        if (GameManager.Instance != null && GameManager.Instance.isSomeoneBuilding && !isBuilding)
        {
            agent.isStopped = true;
            return;
        }

        Transform targetStone = null;
        float closestDist = float.MaxValue;

        foreach (Transform s in StonesManager.Instance.stones)
        {
            Rigidbody rb = s.GetComponent<Rigidbody>();
            bool isKnockedDown = rb != null && !rb.isKinematic;
            if (isKnockedDown)
            {
                float d = Vector3.Distance(transform.position, s.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    targetStone = s;
                }
            }
        }

        if (targetStone != null)
        {
            agent.isStopped = false;
            agent.SetDestination(targetStone.position);

            if (Vector3.Distance(transform.position, targetStone.position) < buildDistance)
                StartCoroutine(BuildProcess(targetStone));
        }
        else
        {
            agent.isStopped = true;
        }
    }

    IEnumerator BuildProcess(Transform stone)
    {
        if (GameManager.Instance != null && GameManager.Instance.isSomeoneBuilding)
        {
            isBuilding = false;
            yield break;
        }

        isBuilding = true;
        if (GameManager.Instance != null)
            GameManager.Instance.isSomeoneBuilding = true;

        agent.isStopped = true;

        yield return new WaitForSeconds(buildDelay);

        if (!isHit && hunterTransform != null)
        {
            float distanceToHunter = Vector3.Distance(transform.position, hunterTransform.position);
            if (distanceToHunter >= safetyDistance)
            {
                int nextPlace = StonesManager.Instance.builtStonesCount;
                if (nextPlace < StonesManager.Instance.stones.Length)
                    StonesManager.Instance.PlaceStoneAt(stone, nextPlace);
            }
        }

        isBuilding = false;
        if (GameManager.Instance != null)
            GameManager.Instance.isSomeoneBuilding = false;

        agent.isStopped = false;
    }

    public IEnumerator PlayDeathAndDisable()
    {
        if (dieSound != null && audioSource != null)
            audioSource.PlayOneShot(dieSound);

        if (animator != null) animator.SetTrigger("Die");
        yield return new WaitForSeconds(1f);
        gameObject.SetActive(false);
    }

    public void Eliminate()
    {
        isEliminated = true;
        if (isBuilding)
        {
            StopAllCoroutines();
            isBuilding = false;
            if (GameManager.Instance != null)
                GameManager.Instance.isSomeoneBuilding = false;
        }
        StartCoroutine(PlayDeathAndDisable());
    }
}