using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Win/Lose Panels")]
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("Win/Lose Reason Texts")]
    public TextMeshProUGUI winReasonText;
    public TextMeshProUGUI loseReasonText;

    [Header("HUD Texts")]
    public TextMeshProUGUI buildersRemainingText;
    public TextMeshProUGUI stonesBuiltText;

    [Header("Role Announcement")]
    public TextMeshProUGUI roleAnnouncementText;

    [Header("Rewards")]
    [SerializeField] private int winCoinsReward = 100;
    [SerializeField] private TextMeshProUGUI coinsEarnedText;
    [Header("Navigation Buttons")]
    [SerializeField] private string mainMenuSceneName = "Main";
    [SerializeField] private string shopSceneName = "Main";

    private int totalStones = 0;
    private int totalBuilders = 0;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        HideAll();
        if (roleAnnouncementText != null)
            roleAnnouncementText.gameObject.SetActive(false);
    }

    private void Start() { }

    public void GoToMainMenu()
{
    Time.timeScale = 1f;
    UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
}

public void GoToShop()
{
    Time.timeScale = 1f;
    UnityEngine.SceneManagement.SceneManager.LoadScene(shopSceneName);
}
    public void ShowRoleAnnouncement(GameRole playerRole)
    {
        if (roleAnnouncementText == null) return;
        roleAnnouncementText.text = playerRole == GameRole.Hunter
            ? "You are the HUNTER!" : "You are a BUILDER!";
        roleAnnouncementText.color = playerRole == GameRole.Hunter
            ? Color.red : Color.cyan;
        roleAnnouncementText.gameObject.SetActive(true);
        StartCoroutine(HideAnnouncementAfterDelay(3f));
    }

    private IEnumerator HideAnnouncementAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (roleAnnouncementText != null)
            roleAnnouncementText.gameObject.SetActive(false);
    }

    public void SetTotals(int builders, int stones)
    {
        totalBuilders = builders;
        totalStones = stones;
        UpdateBuildersRemaining(totalBuilders);
        UpdateStonesBuilt(0, totalStones);
    }

    public void UpdateBuildersRemaining(int remaining)
    {
        if (buildersRemainingText != null)
            buildersRemainingText.text = "Builders: " + remaining + " / " + totalBuilders;
    }

    public void UpdateStonesBuilt(int built, int total)
    {
        if (stonesBuiltText != null)
            stonesBuiltText.text = "Stones Built: " + built + " / " + total;
    }

    public void ShowEliminatedScreen()
    {
        StopAllCoroutines();
        HideAll();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (losePanel != null) losePanel.SetActive(true);
        if (loseReasonText != null)
            loseReasonText.text = "You have been eliminated!";
        if (coinsEarnedText != null)
            coinsEarnedText.text = "";
        Time.timeScale = 0f;
    }

    public void ShowResult(GameRole winningRole, GameRole playerRole)
    {
        StopAllCoroutines();
        HideAll();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        bool playerWon = (winningRole == playerRole);

        if (playerWon && CurrencyManager.Instance != null)
{
    CurrencyManager.Instance.AddCoins(winCoinsReward);
    if (coinsEarnedText != null)
    {
        coinsEarnedText.text = "+ " + winCoinsReward + " Coins!";
        Debug.Log("Coins Text Set: " + coinsEarnedText.text); // ← للتأكد
    }
    else
        Debug.LogWarning("coinsEarnedText is NULL!");
}

        if (playerWon)
        {
            if (winPanel != null) winPanel.SetActive(true);
            if (winReasonText != null)
                winReasonText.text = playerRole == GameRole.Hunter
                    ? "You eliminated all the builders!"
                    : "You rebuilt the tower!";
        }
        else
        {
            if (losePanel != null) losePanel.SetActive(true);
            if (loseReasonText != null)
                loseReasonText.text = playerRole == GameRole.Hunter
                    ? "The builders rebuilt the tower!"
                    : "Your team was eliminated!";
        }

        Time.timeScale = 0f;
    }

    public void HideAll()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        HideAll();
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}