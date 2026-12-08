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
    private GameObject attachedModel;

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
        ApplyModel();
    }

    public void ApplyModel()
    {
        if (candyIngredient == null) return;

        if (candyIngredient.ModelPrefab != null)
        {
            AttachModel(candyIngredient.ModelPrefab);
            return;
        }

        m_filter = GetComponent<MeshFilter>();
        if (m_filter != null && candyIngredient.model != null)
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

    private void AttachModel(GameObject modelPrefab)
    {
        if (attachedModel != null) Destroy(attachedModel);

        GameObject inactiveHolder = new GameObject("Model Holder");
        inactiveHolder.SetActive(false);

        attachedModel = Instantiate(modelPrefab, inactiveHolder.transform);
        attachedModel.name = modelPrefab.name;
        StripToVisuals(attachedModel);

        Transform model = attachedModel.transform;
        model.SetParent(transform, false);
        model.localPosition = candyIngredient.ModelOffset;
        model.localRotation = Quaternion.Euler(candyIngredient.ModelRotation);
        model.localScale = modelPrefab.transform.localScale * candyIngredient.ModelScale;
        Destroy(inactiveHolder);

        foreach (Transform child in attachedModel.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = gameObject.layer;

        MeshRenderer placeholder = GetComponent<MeshRenderer>();
        if (placeholder != null) placeholder.enabled = false;

        FitColliderToModel();
    }

    private static void StripToVisuals(GameObject model)
    {
        foreach (MonoBehaviour behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(behaviour);
        foreach (Joint joint in model.GetComponentsInChildren<Joint>(true)) DestroyImmediate(joint);
        foreach (Collider modelCollider in model.GetComponentsInChildren<Collider>(true)) DestroyImmediate(modelCollider);
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
        foreach (UnityEngine.AI.NavMeshAgent agent in model.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(agent);
        foreach (AudioSource source in model.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(source);
    }

    private void FitColliderToModel()
    {
        BoxCollider collider = GetComponent<BoxCollider>();
        if (collider == null || attachedModel == null) return;

        bool hasBounds = false;
        Bounds localBounds = new Bounds();

        foreach (Renderer modelRenderer in attachedModel.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = null;
            if (modelRenderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else
            {
                MeshFilter filter = modelRenderer.GetComponent<MeshFilter>();
                if (filter != null) mesh = filter.sharedMesh;
            }
            if (mesh == null) continue;

            Matrix4x4 toIngredient = transform.worldToLocalMatrix * modelRenderer.transform.localToWorldMatrix;
            Bounds meshBounds = mesh.bounds;
            Vector3 min = meshBounds.min;
            Vector3 max = meshBounds.max;

            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 local = toIngredient.MultiplyPoint3x4(point);

                if (!hasBounds)
                {
                    localBounds = new Bounds(local, Vector3.zero);
                    hasBounds = true;
                }
                else localBounds.Encapsulate(local);
            }
        }

        if (!hasBounds) return;

        collider.center = localBounds.center;
        collider.size = localBounds.size;
    }

    private void OnTriggerEnter(Collider other)
    {
        
    }
}
