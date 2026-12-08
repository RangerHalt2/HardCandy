using System;
using UnityEngine;

public class TrespassWarning : MonoBehaviour
{
    private static TrespassWarning instance;

    public static TrespassWarning Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<TrespassWarning>();
            if (instance == null) instance = new GameObject("Trespass Warning").AddComponent<TrespassWarning>();
            return instance;
        }
    }

    public bool IsActive { get; private set; }
    public float Duration { get; private set; }
    public float RemainingSeconds { get; private set; }

    public event Action<float> Started;
    public event Action<bool> Ended;

    private int penalty;
    private PrisonZone returnZone;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    public static void CancelIfActive()
    {
        if (instance != null) instance.Cancel();
    }

    public void Begin(float duration, int trespassPenalty, PrisonZone catchingZone = null)
    {
        if (IsActive) return;

        returnZone = catchingZone;
        Duration = Mathf.Max(0f, duration);
        RemainingSeconds = Duration;
        penalty = Mathf.Abs(trespassPenalty);
        IsActive = true;

        Started?.Invoke(Duration);
    }

    public void Cancel()
    {
        if (IsActive) Finish(false);
    }

    private void Update()
    {
        if (!IsActive) return;

        if (!IsPlayerTrespassing())
        {
            Finish(false);
            return;
        }

        RemainingSeconds -= Time.deltaTime;
        if (RemainingSeconds > 0f) return;

        RemainingSeconds = 0f;
        Finish(true);
        Punish();
    }

    private static bool IsPlayerTrespassing()
    {
        PrisonZone zone = PrisonZone.CurrentPlayerZone;
        return zone != null && zone.SecurityLevel != null && !zone.SecurityLevel.IsSafeZone;
    }

    private void Punish()
    {
        PlayerMoney money = FindAnyObjectByType<PlayerMoney>();
        if (money != null) money.CurrentMoney -= penalty;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (GuardManager.Instance != null) GuardManager.Instance.TeleportPlayerForZone(player, returnZone);
        else Debug.LogWarning("[TrespassWarning] No GuardManager in the scene; can't teleport the player.");
    }

    private void Finish(bool expired)
    {
        IsActive = false;
        Ended?.Invoke(expired);
    }
}
