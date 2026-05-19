using UnityEngine;
using UnityEngine.Events;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    private const string COINS_KEY = "PlayerCoins";
    public UnityEvent onCurrencyChanged;

    private void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    public int GetCoins() => PlayerPrefs.GetInt(COINS_KEY, 0);

    public void AddCoins(int amount)
    {
        PlayerPrefs.SetInt(COINS_KEY, GetCoins() + amount);
        PlayerPrefs.Save();
        onCurrencyChanged?.Invoke();
    }

    public bool SpendCoins(int amount)
    {
        if (GetCoins() < amount) return false;
        PlayerPrefs.SetInt(COINS_KEY, GetCoins() - amount);
        PlayerPrefs.Save();
        onCurrencyChanged?.Invoke();
        return true;
    }
}