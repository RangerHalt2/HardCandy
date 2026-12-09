using UnityEngine;
using TMPro;

public class PlayerMoney : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI moneyText;

    [Tooltip("Money the player starts the game with. Can be negative to start in debt")]
    [SerializeField] private int startingMoney = 0;

    private int currentMoney = 0;

    //Fired with how much the money went up (positive) or down (negative), e.g. for GameEventAudio
    public event System.Action<int> MoneyChanged;

    // Public getter/setter, hidden in the inspector
    public int CurrentMoney
    {
        get { return currentMoney; }
        set
        {
            int change = value - currentMoney;
            currentMoney = value;
            UpdateUI();
            if (change != 0) MoneyChanged?.Invoke(change);
        }
    }

    private void Awake()
    {
        currentMoney = startingMoney;
    }

    private void Start()
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (moneyText != null)
        {
            moneyText.text = "$" + currentMoney;
        }
    }

    //Testing helpers: right-click the component header in Play Mode to use these
    [ContextMenu("DEBUG/Add $100")]
    private void DebugAdd100() { CurrentMoney += 100; }

    [ContextMenu("DEBUG/Remove $100")]
    private void DebugRemove100() { CurrentMoney -= 100; }
}
