using UnityEngine;

public class PlayerHitbox : MonoBehaviour
{
    private PlayerController playerController;

    private void Start()
    {
        playerController = GetComponentInParent<PlayerController>();

        if (playerController == null)
            Debug.LogError("PlayerHitbox: ما لقى PlayerController على الـ Parent!");
        else
            Debug.Log("PlayerHitbox: تم ربط PlayerController بنجاح ✅");
    }

    private void OnTriggerEnter(Collider other)
    {
        // ✅ هذا يطبع أي شي يدخل الـ Trigger
        Debug.Log("Hitbox triggered by: " + other.gameObject.name + " | Tag: " + other.tag);

        if (playerController == null)
        {
            Debug.LogError("PlayerHitbox: playerController = null!");
            return;
        }

        Debug.Log("Player Role: " + playerController.currentRole);
        Debug.Log("Game State: " + GameManager.Instance?.currentState);

        if (playerController.currentRole != GameRole.Builder)
        {
            Debug.Log("ما اشتغل: اللاعب مش Builder");
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.currentState != GameState.ActionPhase)
        {
            Debug.Log("ما اشتغل: GameState مش ActionPhase - الحالة: " + GameManager.Instance?.currentState);
            return;
        }

        if (other.CompareTag("Ball") || other.CompareTag("PlayerBall"))
        {
            Debug.Log("✅ الكرة أصابت اللاعب! EliminatePlayer يشتغل...");
            playerController.EliminatePlayer();
        }
        else
        {
            Debug.Log("الكرة تاغها غلط: " + other.tag + " | المطلوب: Ball أو PlayerBall");
        }
    }
}