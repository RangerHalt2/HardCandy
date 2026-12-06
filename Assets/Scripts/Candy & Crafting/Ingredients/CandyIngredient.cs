using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class CandyIngredient : MonoBehaviour, IPickUp, IInteractable, IContraband
{
    //Ingredient spawners will override this field with their Scriptable Object of Ingredient and then the code will follow the start function updating the ingredient to be the new item
    public CandyItem_ScriptableObjects candyIngredient; 

    [Tooltip("How much this ingredient costs to buy. Later used to work out the value of candy made from it")]
    public float value = 10f;

    private MeshFilter m_filter;

    public bool IsContraband => candyIngredient != null && candyIngredient.IsContraband;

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

    private void Start()
    {
        m_filter = GetComponent<MeshFilter>();
        if (m_filter != null && candyIngredient != null && candyIngredient.model)
        {
            m_filter.mesh = candyIngredient.model;

            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.center = m_filter.mesh.bounds.center;
                collider.size = m_filter.mesh.bounds.size;
            }

        }

    }

    private void OnTriggerEnter(Collider other)
    {
        
    }
}
