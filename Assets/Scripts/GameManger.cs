using UnityEngine;
using System.Collections.Generic;

public enum GameRole { Hunter, Builder }
public enum GameState { Setup, KnockingStones, ActionPhase, RoundOver }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Entities")]
    public GameObject player;
    public List<GameObject> npcs;

    [Header("Game Status")]
    public GameState currentState;
    public GameObject currentHunter;
    public bool isSomeoneBuilding = false;

    private int activeBuildersCount;

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); }
    }

    private void Start() { }

    private void Update() { }

    public void StartRoundWithPreassignedHunter()
    {
        currentState = GameState.Setup;
        isSomeoneBuilding = false;

        if (currentHunter == player)
            activeBuildersCount = CountBuilderNPCs();
        else
            activeBuildersCount = CountBuilderNPCs() + 1;

        Debug.Log("Active Builders: " + activeBuildersCount);

        if (UIManager.Instance != null && StonesManager.Instance != null)
            UIManager.Instance.SetTotals(activeBuildersCount, StonesManager.Instance.stones.Length);

        if (UIManager.Instance != null && player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null)
                UIManager.Instance.ShowRoleAnnouncement(pc.currentRole);
        }

        currentState = GameState.KnockingStones;

        if (currentHunter != player)
        {
            HunterNPC hunterNPC = currentHunter.GetComponent<HunterNPC>();
            if (hunterNPC != null) hunterNPC.isWaitingForIntro = false;
        }
    }

    public void StartNewRound()
    {
        currentState = GameState.Setup;
        isSomeoneBuilding = false;
        AssignRolesRandomly();
        currentState = GameState.KnockingStones;
        Debug.Log("Round Started! The Hunter is: " + currentHunter.name);

        if (currentHunter != player)
        {
            HunterNPC hunterNPC = currentHunter.GetComponent<HunterNPC>();
            if (hunterNPC != null) hunterNPC.isWaitingForIntro = false;
        }
    }

    private void AssignRolesRandomly()
    {
        GameObject hunterNpcObject = null;
        foreach (GameObject npc in npcs)
        {
            if (npc != null && npc.GetComponent<HunterNPC>() != null)
            { hunterNpcObject = npc; break; }
        }

        if (hunterNpcObject == null || Random.value > 0.5f)
        {
            currentHunter = player;
            activeBuildersCount = CountBuilderNPCs();
        }
        else
        {
            currentHunter = hunterNpcObject;
            activeBuildersCount = CountBuilderNPCs() + 1;
        }
    }

    private int CountBuilderNPCs()
    {
        int count = 0;
        foreach (GameObject npc in npcs)
        {
            if (npc != null && npc.GetComponent<BuilderNPC>() != null)
                count++;
        }
        return count;
    }

    public void OnStonesKnockedDown()
    {
        if (currentState == GameState.KnockingStones)
        {
            currentState = GameState.ActionPhase;
            isSomeoneBuilding = false;
            Debug.Log("Stones are down! Run and Build!");
            DesignateOneRebuilder();
        }
    }

    public void OnBuilderEliminated(GameObject builder)
    {
        if (currentState != GameState.ActionPhase) return;

        activeBuildersCount--;
        Debug.Log(builder.name + " is out! Remaining: " + activeBuildersCount);

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateBuildersRemaining(activeBuildersCount);

        BuilderNPC eliminatedBuilder = builder.GetComponent<BuilderNPC>();
        if (eliminatedBuilder != null && eliminatedBuilder.isDesignatedRebuilder)
        {
            eliminatedBuilder.isDesignatedRebuilder = false;
            AssignNewRebuilder(builder);
        }

        if (activeBuildersCount <= 0)
            RoundEnd(GameRole.Hunter);
    }

    public void OnStonesRebuilt()
    {
        if (currentState == GameState.ActionPhase)
            RoundEnd(GameRole.Builder);
    }

    public void OnPlayerHit()
    {
        if (currentState != GameState.ActionPhase) return;

        PlayerController pc = player?.GetComponent<PlayerController>();
        if (pc != null) pc.EliminatePlayer();

        activeBuildersCount--;
        Debug.Log("Player hit! Remaining builders: " + activeBuildersCount);

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateBuildersRemaining(activeBuildersCount);

        if (activeBuildersCount <= 0)
            RoundEnd(GameRole.Hunter);
    }

    private void RoundEnd(GameRole winningRole)
    {
        currentState = GameState.RoundOver;
        isSomeoneBuilding = false;
        CancelInvoke();

        Debug.Log(winningRole == GameRole.Hunter ? "Hunter Wins!" : "Builders Win!");

        if (UIManager.Instance != null)
        {
            if (player != null && !player.activeInHierarchy) return;

            PlayerController playerController = player?.GetComponent<PlayerController>();
            GameRole playerRole = playerController != null
                ? playerController.currentRole : GameRole.Builder;

            UIManager.Instance.ShowResult(winningRole, playerRole);
        }
    }

    private void DesignateOneRebuilder()
    {
        List<BuilderNPC> activeBuilders = new List<BuilderNPC>();
        foreach (GameObject npc in npcs)
        {
            if (npc == null || !npc.activeInHierarchy) continue;
            BuilderNPC b = npc.GetComponent<BuilderNPC>();
            if (b != null) { b.isDesignatedRebuilder = false; activeBuilders.Add(b); }
        }
        if (activeBuilders.Count > 0)
            activeBuilders[Random.Range(0, activeBuilders.Count)].isDesignatedRebuilder = true;
    }

    private void AssignNewRebuilder(GameObject eliminatedBuilder)
    {
        foreach (GameObject npc in npcs)
        {
            if (npc == null || !npc.activeInHierarchy || npc == eliminatedBuilder) continue;
            BuilderNPC b = npc.GetComponent<BuilderNPC>();
            if (b != null) { b.isDesignatedRebuilder = true; return; }
        }
    }
}