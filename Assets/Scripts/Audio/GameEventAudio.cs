using UnityEngine;

//Plays 2D stings for game-wide events: a new day starting, money going up or down, and winning or losing.
//Finds DayManager, PlayerMoney and WinLossManager itself, and stays quiet about any that aren't in the scene
public class GameEventAudio : MonoBehaviour
{
    [SerializeField] private SoundCue newDay = new SoundCue();
    [SerializeField] private SoundCue moneyGained = new SoundCue();
    [SerializeField] private SoundCue moneySpent = new SoundCue();
    [SerializeField] private SoundCue win = new SoundCue();
    [SerializeField] private SoundCue lose = new SoundCue();

    [Tooltip("Optional. Faded out when the game is won or lost so the sting can be heard")]
    [SerializeField] private MusicPlayer music;
    [SerializeField] private float musicFadeOutSeconds = 1f;

    private AudioSource source;
    private DayManager dayManager;
    private PlayerMoney playerMoney;
    private WinLossManager winLoss;

    private void Awake()
    {
        source = SoundCue.GetOrAddSource(gameObject, 0f);
        source.ignoreListenerPause = true;
    }

    //Start, not OnEnable, so the managers' Awake has already set their Instance
    private void Start()
    {
        dayManager = DayManager.Instance;
        playerMoney = FindAnyObjectByType<PlayerMoney>();
        winLoss = WinLossManager.Instance;

        if (dayManager != null) dayManager.OnNewDay += OnNewDay;
        if (playerMoney != null) playerMoney.MoneyChanged += OnMoneyChanged;
        if (winLoss != null) winLoss.GameEnded += OnGameEnded;
    }

    private void OnDestroy()
    {
        if (dayManager != null) dayManager.OnNewDay -= OnNewDay;
        if (playerMoney != null) playerMoney.MoneyChanged -= OnMoneyChanged;
        if (winLoss != null) winLoss.GameEnded -= OnGameEnded;
    }

    private void OnNewDay(int day) => newDay.Play(source);

    private void OnMoneyChanged(int change)
    {
        if (change > 0) moneyGained.Play(source);
        else moneySpent.Play(source);
    }

    private void OnGameEnded(bool won)
    {
        if (music != null) music.FadeOut(musicFadeOutSeconds);
        (won ? win : lose).Play(source);
    }
}
