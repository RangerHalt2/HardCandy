using System.Collections.Generic;
using UnityEngine;

//One ingredient the computer sells, set up in the inspector
[System.Serializable]
public class SmuggleListing
{
    [Tooltip("Ingredient prefab to sell. Its CandyIngredient gives the name, traits and value (price)")]
    public CandyIngredient ingredient;

    [Tooltip("Hour (0-24) the delivery window opens")]
    public float deliveryStartHour = 21f;

    [Tooltip("Hour (0-24) the delivery window closes. Can be lower than the start to wrap past midnight")]
    public float deliveryEndHour = 2f;

    public int Price => ingredient != null ? Mathf.CeilToInt(ingredient.value) : 0;

    public bool IsDeliveryTime(float hour)
    {
        if (deliveryStartHour <= deliveryEndHour) return hour >= deliveryStartHour && hour < deliveryEndHour;
        return hour >= deliveryStartHour || hour < deliveryEndHour;  //wraps midnight, e.g. 21:00 - 02:00
    }
}

//Put on a stationary object (e.g. a computer). Interacting opens the shop, bought ingredients
//are delivered to the drop point once the in-game clock is inside that listing's delivery window
public class SmugglingComputer : MonoBehaviour, IInteractable
{
    [SerializeField] private List<SmuggleListing> listings = new List<SmuggleListing>();
    [SerializeField] private Transform dropPoint;
    [SerializeField] private SmugglingShopUI shopUI;

    [SerializeField] private bool _canInteract = true;
    [SerializeField] private string[] _denyText = new string[] { "The computer is off." };

    private readonly List<SmuggleListing> pendingOrders = new List<SmuggleListing>();

    public IReadOnlyList<SmuggleListing> Listings => listings;

    #region IInteractable Addressments
    public bool canInteract
    {
        get => _canInteract;
        set => _canInteract = value;
    }

    public string[] denyText
    {
        get => _denyText;
        set => _denyText = value;
    }

    public void Interact()
    {
        if (!canInteract || shopUI == null) return;
        shopUI.Open(this);
    }
    #endregion

    public bool TryBuy(SmuggleListing listing)
    {
        if (listing == null || listing.ingredient == null) return false;

        PlayerMoney pm = FindAnyObjectByType<PlayerMoney>();
        if (pm == null || pm.CurrentMoney < listing.Price)
        {
            Debug.Log("SMUGGLING COMPUTER - can't afford " + listing.ingredient.name);
            return false;
        }

        pm.CurrentMoney -= listing.Price;
        pendingOrders.Add(listing);
        Debug.Log("SMUGGLING COMPUTER - ordered " + listing.ingredient.name);
        return true;
    }

    private void Update()
    {
        if (pendingOrders.Count == 0 || DayManager.Instance == null) return;

        float hour = DayManager.Instance.Hour;
        for (int i = pendingOrders.Count - 1; i >= 0; i--)
        {
            if (!pendingOrders[i].IsDeliveryTime(hour)) continue;

            Deliver(pendingOrders[i]);
            pendingOrders.RemoveAt(i);
        }
    }

    private void Deliver(SmuggleListing listing)
    {
        Transform point = dropPoint != null ? dropPoint : transform;
        Instantiate(listing.ingredient.gameObject, point.position, Quaternion.identity);
    }
}
