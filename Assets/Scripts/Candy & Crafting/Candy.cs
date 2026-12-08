using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Candy : MonoBehaviour, IInteractable, IPickUp, IContraband
{

    public string CandyName;
    public List<Traits_ScriptableObjects> traits;

    [Tooltip("Tick on a candy prefab to make it always contraband. Crafted candy is also contraband if any ingredient was")]
    public bool isContraband;
    public bool IsContraband => isContraband;

    [Tooltip("Untick for candy no NPC will buy, e.g. throwable solid rock candy")]
    public bool canBeSold = true;

    [SerializeField] private Sprite inventoryImg;
    public Sprite InventoryImg => inventoryImg;

    #region IInteractable Addressments
    public bool canInteract { get; set; } = true;

    public string[] denyText { get; set; }

    public void Interact()
    {
        if (!canInteract) return;
        PlayerInventory playerInventory = GameObject.FindAnyObjectByType<PlayerInventory>();

        if (playerInventory == null)
        {
            Debug.LogError("CANDY INGREDIENT - CRITICAL ERROR THE PLAYER INVENTORY IS NOT FOUND");
            return;
        }

        playerInventory.PickUpItem(gameObject);
    }
    #endregion
    public bool HasTrait(Traits_ScriptableObjects trait)
    {
        return trait != null && traits.Contains(trait);
    }


}
