using System.Collections.Generic;
using UnityEngine;

//Holds every part of the prison and which ones the player owns
public class PrisonOwnership : MonoBehaviour
{
    public static PrisonOwnership Instance { get; private set; }

    [Tooltip("Every part of the prison that exists")]
    public PrisonPart_ScriptableObjects[] allParts;

    [Tooltip("Parts the player owns. Add some here to start the game owning them")]
    [SerializeField] private List<PrisonPart_ScriptableObjects> ownedParts = new List<PrisonPart_ScriptableObjects>();

    [Tooltip("If on, parts can be bought without enough money, putting the player in debt (but never past the WinLossManager debt limit)")]
    [SerializeField] private bool allowBuyingOnCredit = false;

    private void Awake()
    {
        Instance = this;
    }

    public bool Owns(PrisonPart_ScriptableObjects part)
    {
        return ownedParts.Contains(part);
    }

    public bool TryBuy(PrisonPart_ScriptableObjects part)
    {
        if (part == null || Owns(part)) return false;

        PlayerMoney pm = FindAnyObjectByType<PlayerMoney>();

        //On credit: can go negative, but not far enough to hit the debt limit and lose instantly
        int lowestAllowed = 0;
        if (allowBuyingOnCredit && WinLossManager.Instance != null) lowestAllowed = WinLossManager.Instance.DebtLimit + 1;

        if (pm == null || pm.CurrentMoney - part.Cost < lowestAllowed)
        {
            Debug.Log("PRISON OWNERSHIP - can't afford " + part.PartName);
            return false;
        }

        pm.CurrentMoney -= part.Cost;
        ownedParts.Add(part);
        Debug.Log("PRISON OWNERSHIP - bought " + part.PartName);

        if (WinLossManager.Instance != null) WinLossManager.Instance.CheckWin();
        return true;
    }
}
