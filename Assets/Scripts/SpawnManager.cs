using System.Collections.Generic;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [Header("نقاط الرسبنة (Spawn Points)")]
    public Transform hunterSpawnPoint;
    public List<Transform> builderSpawnPoints;

    [Header("الشخصيات (Prefabs)")]
    public GameObject playerPrefab;
    public GameObject npcHunterPrefab;
    public GameObject npcBuilderPrefab;

    void Start()
    {
        SpawnCharacters();
    }

public void SpawnCharacters()
{
    bool isPlayerHunter = Random.value > 0.5f;
    GameManager.Instance.npcs.Clear();

    if (isPlayerHunter)
    {
        Debug.Log("القرعة: أنت الهنتر!");

        GameObject spawnedPlayer = Instantiate(playerPrefab, hunterSpawnPoint.position, hunterSpawnPoint.rotation);
        spawnedPlayer.GetComponent<PlayerController>().SetRole(GameRole.Hunter);
        GameManager.Instance.player = spawnedPlayer;

        CameraController cam = Camera.main.GetComponent<CameraController>();
        if (cam != null) cam.SetTarget(spawnedPlayer.transform);

        foreach (Transform spawnPoint in builderSpawnPoints)
        {
            GameObject npc = Instantiate(npcBuilderPrefab, spawnPoint.position, spawnPoint.rotation);
            GameManager.Instance.npcs.Add(npc);
        }

        // ✅ حدد الهنتر قبل ما تبدأ الجولة
        GameManager.Instance.currentHunter = spawnedPlayer;
    }
    else
    {
        Debug.Log("القرعة: أنت بنّاء!");

        GameObject hunterNpc = Instantiate(npcHunterPrefab, hunterSpawnPoint.position, hunterSpawnPoint.rotation);
        GameManager.Instance.npcs.Add(hunterNpc);

        GameObject spawnedPlayer = Instantiate(playerPrefab, builderSpawnPoints[0].position, builderSpawnPoints[0].rotation);
        spawnedPlayer.GetComponent<PlayerController>().SetRole(GameRole.Builder);
        GameManager.Instance.player = spawnedPlayer;

        CameraController cam = Camera.main.GetComponent<CameraController>();
        if (cam != null) cam.SetTarget(spawnedPlayer.transform);

        for (int i = 1; i < builderSpawnPoints.Count; i++)
        {
            GameObject npc = Instantiate(npcBuilderPrefab, builderSpawnPoints[i].position, builderSpawnPoints[i].rotation);
            GameManager.Instance.npcs.Add(npc);
        }

        // ✅ حدد الهنتر قبل ما تبدأ الجولة
        GameManager.Instance.currentHunter = hunterNpc;
    }

    // ✅ ابدأ الجولة بدون ما تغير الأدوار
    GameManager.Instance.StartRoundWithPreassignedHunter();
}
}