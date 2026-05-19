using UnityEngine;

public class Stone : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ball"))
        {
            Debug.Log("Stone Hit by Ball!");

            // شرط: نتفعّل بس لما نكون بمرحلة إسقاط الحجار
            if (GameManager.Instance != null && 
                GameManager.Instance.currentState == GameState.KnockingStones)
            {
                // أوقع كل الحجار
                StonesManager.Instance.KnockStones();
                // غيّر حالة اللعبة (الـ GameManager فيه فحص داخلي ما يشتغل مرتين)
                GameManager.Instance.OnStonesKnockedDown();
            }
        }
    }
}