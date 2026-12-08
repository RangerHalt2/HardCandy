using TMPro;
using UnityEngine;

//Win: own every part in the requirements list
//Loss: a requirement's day ends without owning its part, or money drops to the debt limit
public class WinLossManager : MonoBehaviour
{
    public static WinLossManager Instance { get; private set; }

    [System.Serializable]
    public class PartRequirement
    {
        public PrisonPart_ScriptableObjects part;
        [Tooltip("Must own the part by the end of this day")]
        public int day;
    }

    [Header("Rules")]
    [SerializeField] private PartRequirement[] requirements;
    [Tooltip("Lose when money is at or below this (e.g. -50)")]
    [SerializeField] private int debtLimit = -50;

    [Header("UI")]
    [SerializeField] private Canvas gameCanvas;
    [SerializeField] private Canvas winCanvas;
    [SerializeField] private Canvas lossCanvas;
    [Tooltip("Optional. Gets set to the reason the player lost")]
    [SerializeField] private TextMeshProUGUI lossReasonText;

    public int DebtLimit => debtLimit;

    //Fired once when the game is over: true if the player won, e.g. for GameEventAudio
    public event System.Action<bool> GameEnded;

    private PlayerMoney playerMoney;
    private bool gameOver = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        playerMoney = FindAnyObjectByType<PlayerMoney>();
        if (playerMoney == null) Debug.LogWarning("WIN LOSS MANAGER - no PlayerMoney in scene, debt loss is off");
        if (PrisonOwnership.Instance == null) Debug.LogError("WIN LOSS MANAGER - no PrisonOwnership in scene");

        foreach (PartRequirement req in requirements)
        {
            if (req.part == null) Debug.LogWarning("WIN LOSS MANAGER - a requirement has no part assigned, it will be ignored");
        }

        if (DayManager.Instance == null)
        {
            Debug.LogError("WIN LOSS MANAGER - no DayManager in scene");
            return;
        }
        DayManager.Instance.OnNewDay += CheckDeadlines;
    }

    private void OnDestroy()
    {
        if (DayManager.Instance != null) DayManager.Instance.OnNewDay -= CheckDeadlines;
    }

    private void Update()
    {
        if (!gameOver && playerMoney != null && playerMoney.CurrentMoney <= debtLimit)
        {
            Lose("You fell too deep into debt ($" + playerMoney.CurrentMoney + ").");
        }
    }

    //Runs when a new day starts, so "day" is the day that just began
    private void CheckDeadlines(int day)
    {
        if (gameOver || PrisonOwnership.Instance == null) return;

        foreach (PartRequirement req in requirements)
        {
            if (req.part == null) continue;
            if (day > req.day && !PrisonOwnership.Instance.Owns(req.part))
            {
                Lose("You didn't buy the " + req.part.PartName + " by day " + req.day + ".");
                return;
            }
        }
    }

    public void CheckWin()
    {
        if (gameOver || PrisonOwnership.Instance == null) return;

        bool anyRequirement = false;
        foreach (PartRequirement req in requirements)
        {
            if (req.part == null) continue;
            anyRequirement = true;
            if (!PrisonOwnership.Instance.Owns(req.part)) return;
        }
        if (anyRequirement) EndGame(true);
    }

    private void Lose(string reason)
    {
        Debug.Log("WIN LOSS MANAGER - lost: " + reason);
        if (lossReasonText != null) lossReasonText.text = reason;
        EndGame(false);
    }

    private void EndGame(bool won)
    {
        gameOver = true;

        if (gameCanvas != null) gameCanvas.gameObject.SetActive(false);
        if (won && winCanvas != null) winCanvas.gameObject.SetActive(true);
        if (!won && lossCanvas != null) lossCanvas.gameObject.SetActive(true);

        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.blockInputs = true;
        if (DayManager.Instance != null) DayManager.Instance.enabled = false;   // stop the clock
        if (PauseController.instance != null) PauseController.instance.canPause = false;   // resuming would unblock the player

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameEnded?.Invoke(won);
    }

    public void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Quit does nothing in the editor
#endif
    }
}
