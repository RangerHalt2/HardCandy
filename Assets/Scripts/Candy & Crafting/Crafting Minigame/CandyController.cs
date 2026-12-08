using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.UI.Image;

public class CandyController : MonoBehaviour, IInteractable
{

    [SerializeField] private List<GameObject> ingredients;
    [SerializeField] private GameObject candyPrefab;
    [SerializeField] private CandyRecipeBook_ScriptableObjects recipeBook;
    [SerializeField] private Transform candyTransform;

    private Camera playerCamera;
    [SerializeField] private Camera stationCamera;

    [SerializeField] private bool isCrafting = false;
    [SerializeField] private GameObject craftConfirmPopup;
    [SerializeField] private Button craftButton;
    [SerializeField] private Button cancelButton;

    [SerializeField] private List<CraftingStep> craftingSteps = new List<CraftingStep>();
    private int currentStep = -1;
    private bool IsInCraftingStep => currentStep >= 0;

    private Camera cam;
    private LayerMask ingredientLayer;

    private InputHandler m_handler;

    //For CraftingAudio and anything else that wants to react to the station
    public event System.Action IngredientAdded;
    public event System.Action CandyFinished;

    //LB: work stations should be prefabbed objects and this dragZone in the end will need to be on the prefab and then will be assigned in the prefab
    //LB: if multiple work stations are added in one scene, it would be easy to set up the game to update WHICH workstation they're at and get a reference to the proper drag zone
    [SerializeField] private BoxCollider dragZone;

    private Transform held;
    private Rigidbody heldRb;
    private Plane dragPlane;
    private Vector3 grabOffset;

    #region IInteractable Addressments
    public bool canInteract { get; set; } = true;

    public string[] denyText { get; set; }

    public void Interact()
    {
        if (!canInteract) return;
        //Enter();
        InventoryCheck();
    }
    #endregion

    private void Start()
    {
        m_handler = GameObject.FindAnyObjectByType<InputHandler>().GetComponent<InputHandler>();
        ingredientLayer = LayerMask.GetMask("Ingredient");

        if (cam == null)
        {
            cam = GameObject.FindAnyObjectByType<Camera>().GetComponent<Camera>();
        }
    }

    private void Update()
    {
        HandleIngredientPickUp();
        HandleEarlyExit();
        if (IsInCraftingStep) UpdateCraftButton();
    }

    #region Add Ingredients

    #endregion

    #region Pot Collision Handling
    [SerializeField] private TriggerRelay potTrigger;
    void OnEnable()
    {
        potTrigger.Entered += OnPotEntered;
        if (craftButton != null) craftButton.onClick.AddListener(CraftCandy);
        if (cancelButton != null) cancelButton.onClick.AddListener(CancelCraft);
        foreach (CraftingStep step in craftingSteps)
        {
            if (step != null) step.Completed += OnStepCompleted;
        }
    }

    void OnDisable()
    {
        potTrigger.Entered -= OnPotEntered;
        if (craftButton != null) craftButton.onClick.RemoveListener(CraftCandy);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelCraft);
        foreach (CraftingStep step in craftingSteps)
        {
            if (step != null) step.Completed -= OnStepCompleted;
        }
    }
    void OnPotEntered(Collider other)
    {
        if (!isCrafting) return;
        if (other.gameObject.CompareTag("Ingredient"))
        {
            if (ingredients.Contains(other.gameObject)) return;

            RemoveFromStash(other.gameObject);
            ingredients.Add(other.gameObject);
            other.gameObject.SetActive(false);

            UpdateCraftButton();
            IngredientAdded?.Invoke();
        }
    }
    private void RemoveFromStash(GameObject ingredient)
    {
        ItemStash stash = GetComponent<ItemStash>();
        if (stash == null) return;

        for (int i = 0; i < stash.inventory.Length; i++)
        {
            GameObject item = stash.inventory[i];
            if (item == null) continue;

            if (item == ingredient || ingredient.transform.IsChildOf(item.transform))
            {
                stash.SetItem(i, null);
                return;
            }
        }
    }

    private void ClearPot()
    {
        foreach (GameObject ingredient in ingredients)
        {
            if (ingredient != null) Destroy(ingredient);
        }
        ingredients.Clear();
    }
    #endregion

    #region Create Candy

    public void CraftCandy()
    {
        if (IsInCraftingStep)
        {
            craftingSteps[currentStep].Confirm();
            return;
        }

        if (!CanCraft()) return;

        currentStep = -1;
        StartNextStep();
    }

    private void StartNextStep()
    {
        currentStep++;
        while (currentStep < craftingSteps.Count && craftingSteps[currentStep] == null) currentStep++;

        if (currentStep >= craftingSteps.Count)
        {
            currentStep = -1;
            FinishCandy();
            return;
        }

        craftingSteps[currentStep].Begin(stationCamera);
    }

    private void OnStepCompleted(CraftingStep step)
    {
        if (!IsInCraftingStep || craftingSteps[currentStep] != step) return;
        StartNextStep();
    }

    private void AbortCraftingStep()
    {
        if (!IsInCraftingStep) return;

        CraftingStep step = craftingSteps[currentStep];
        currentStep = -1;
        if (step != null) step.Abort();
    }

    private void FinishCandy()
    {
        List<CandyItem_ScriptableObjects> potIngredients = GetPotIngredients();

        GameObject prefabToSpawn = candyPrefab;
        string candyName = BuildGenericCandyName(potIngredients);

        if (recipeBook != null && recipeBook.TryFindRecipe(potIngredients, out CandyRecipe_ScriptableObjects recipe))
        {
            if (recipe.CandyPrefab != null) prefabToSpawn = recipe.CandyPrefab;
            if (!string.IsNullOrWhiteSpace(recipe.CandyName)) candyName = recipe.CandyName;
        }

        GameObject newCandy = Instantiate(prefabToSpawn, candyTransform.position, Quaternion.identity);
        Candy candyRef = newCandy.GetComponent<Candy>();
        if (candyRef != null)
        {
            candyRef.CandyName = candyName;
            candyRef.traits = CollectTraits(potIngredients);
            candyRef.isContraband = candyRef.isContraband || potIngredients.Exists(ingredient => ingredient.IsContraband);
        }
        else
        {
            Debug.LogError($"CANDY CONTROLLER - {prefabToSpawn.name} has no Candy component; name and traits not applied.");
        }

        ItemStash stashedInventory = GetComponent<ItemStash>();
        for (int i = 0; i < stashedInventory.inventory.Length; i++)
        {
            stashedInventory.inventory[i] = null;
        }

        ClearPot();
        Exit();
        CandyFinished?.Invoke();
    }

    public void CancelCraft()
    {
        if (!isCrafting) return;
        ClearPot();
        Exit();
    }

    private bool CanCraft()
    {
        if (!isCrafting) return false;
        if (MatchesRecipe()) return true;

        return HasIngredientOfType(IngredientType.Base)
            && HasIngredientOfType(IngredientType.Enhancer);
    }

    private bool MatchesRecipe()
    {
        return recipeBook != null && recipeBook.TryFindRecipe(GetPotIngredients(), out _);
    }

    private bool HasIngredientOfType(IngredientType type)
    {
        foreach (GameObject ingredient in ingredients)
        {
            if (ingredient == null) continue;

            CandyIngredient candyIngredient = ingredient.GetComponent<CandyIngredient>();
            if (candyIngredient == null || candyIngredient.candyIngredient == null) continue;

            if (candyIngredient.candyIngredient.Type == type) return true;
        }
        return false;
    }

    private void SetCraftConfirmPopup(bool visible)
    {
        if (craftConfirmPopup != null) craftConfirmPopup.SetActive(visible);
    }

    private void UpdateCraftButton()
    {
        if (craftButton == null) return;

        craftButton.interactable = IsInCraftingStep
            ? craftingSteps[currentStep].CanConfirm
            : CanCraft();
    }

    private List<CandyItem_ScriptableObjects> GetPotIngredients()
    {
        List<CandyItem_ScriptableObjects> ret = new List<CandyItem_ScriptableObjects>();
        foreach (GameObject ingredient in ingredients)
        {
            if (ingredient == null) continue;

            CandyIngredient candyIngredient = ingredient.GetComponent<CandyIngredient>();
            if (candyIngredient != null && candyIngredient.candyIngredient != null)
            {
                ret.Add(candyIngredient.candyIngredient);
            }
        }
        return ret;
    }

    private List<Traits_ScriptableObjects> CollectTraits(List<CandyItem_ScriptableObjects> potIngredients)
    {
        List<Traits_ScriptableObjects> ret = new List<Traits_ScriptableObjects>();
        foreach (CandyItem_ScriptableObjects ingredient in potIngredients)
        {
            if (ingredient.IngredientTraits == null) continue;

            foreach (Traits_ScriptableObjects trait in ingredient.IngredientTraits)
            {
                if (trait != null && !ret.Contains(trait)) ret.Add(trait);
            }
        }
        return ret;
    }

    private string BuildGenericCandyName(List<CandyItem_ScriptableObjects> potIngredients)
    {
        string baseName = "Candy";
        CandyItem_ScriptableObjects baseIngredient = potIngredients.Find(i => i.Type == IngredientType.Base);
        if (baseIngredient != null)
        {
            baseName = string.IsNullOrWhiteSpace(baseIngredient.BaseCandyName)
                ? baseIngredient.IngredientName
                : baseIngredient.BaseCandyName;
        }

        List<string> modifiers = new List<string>();
        AddNameModifiers(potIngredients, IngredientType.Enhancer, modifiers);
        AddNameModifiers(potIngredients, IngredientType.Topping, modifiers);

        if (modifiers.Count == 0) return baseName;
        return $"{JoinModifiers(modifiers)} {baseName}";
    }

    private void AddNameModifiers(List<CandyItem_ScriptableObjects> potIngredients, IngredientType type, List<string> modifiers)
    {
        foreach (CandyItem_ScriptableObjects ingredient in potIngredients)
        {
            if (ingredient.Type != type || ingredient.IngredientTraits == null) continue;

            foreach (Traits_ScriptableObjects trait in ingredient.IngredientTraits)
            {
                if (trait == null || string.IsNullOrWhiteSpace(trait.TraitNameMod)) continue;
                if (!modifiers.Contains(trait.TraitNameMod)) modifiers.Add(trait.TraitNameMod);
            }
        }
    }

    private string JoinModifiers(List<string> modifiers)
    {
        if (modifiers.Count == 1) return modifiers[0];

        string allButLast = string.Join(", ", modifiers.GetRange(0, modifiers.Count - 1));
        return $"{allButLast} and {modifiers[modifiers.Count - 1]}";
    }

    #endregion

    #region Enter/Exit Workbench Logic
    
    private void InventoryCheck()
    {
        ContainerUIController containerController = GameObject.FindAnyObjectByType<ContainerUIController>(FindObjectsInactive.Include);
        if (containerController == null)
        {
            Debug.LogError("CANDY CONTROLLER - container ui controller not found and cannot be opened; returning.");
            return;
        }
        containerController.gameObject.SetActive(true);
        ItemStash itemStash = GetComponent<ItemStash>();
        containerController.SpawnInventorySlots(itemStash);
    }
    
    public void Enter()
    {
        playerCamera = Camera.main;
        playerCamera.enabled = false;
        stationCamera.enabled = true;

        //Tell the player controller to not be in use
        PlayerController pc = GameObject.FindAnyObjectByType<PlayerController>();
        if (pc == null)
        {
            Debug.LogError("CANDY CONTROLLER - THE PLAYER CONTROLLER COULD NOT BE FOUND");
            return;
        }
        pc.blockInputs = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isCrafting = true;

        SetCraftConfirmPopup(true);
        UpdateCraftButton();
    }

    private void Exit()
    {
        AbortCraftingStep();
        SetCraftConfirmPopup(false);
        stationCamera.enabled = false;
        playerCamera.enabled = true;

        PlayerController pc = GameObject.FindAnyObjectByType<PlayerController>();
        if (pc == null)
        {
            Debug.LogError("CANDY CONTROLLER - THE PLAYER CONTROLLER COULD NOT BE FOUND");
            return;
        }
        pc.blockInputs = false;
        isCrafting = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        InteractionPrompt prompt = GameObject.FindAnyObjectByType<InteractionPrompt>();
        if (prompt != null)
        {
            prompt.canShowPrompt = true;
            prompt.lastCollider = null;
        }
    }

    private void HandleEarlyExit()
    {
        if(m_handler != null && m_handler.EscapeTriggered && isCrafting)
        {
            if (IsInCraftingStep) CancelCraft();
            else Exit();
        }
    }
    #endregion

    #region Ingredient PickUp
    private void HandleIngredientPickUp()
    {
        if (m_handler == null || !isCrafting || IsInCraftingStep) return;

        if (m_handler.ClickTriggered && (held == null && heldRb == null)) TryPickUp();
        if (m_handler.ClickTriggered && (held != null && heldRb != null)) Drag();
        if (!m_handler.ClickTriggered) Drop();
    }

    private void TryPickUp()
    {
        Debug.Log("CANDY CONTROLLER - Trying PickUp\nPointer Position: " + m_handler.PointerPosition);
        Ray ray = stationCamera.ScreenPointToRay(m_handler.PointerPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, ingredientLayer, QueryTriggerInteraction.Ignore)) return;
        Debug.DrawLine(ray.origin, hit.point, Color.red);
        held = hit.transform;
        heldRb = held.GetComponent<Rigidbody>();
        if (heldRb != null)
        {
            heldRb.isKinematic = true;   // stop physics fighting the drag
        }

        // Plane perpendicular to the camera's forward, passing through the grab point
        dragPlane = new Plane(-stationCamera.transform.forward, hit.point);

        // Keep the object from snapping its center to the cursor
        grabOffset = held.position - hit.point;

        Debug.Log("CANDY CONTROLLER -\nheld is: " + held + "\nheldRb is: " + heldRb);
    }

    private void Drag()
    {
        Debug.Log("CANDY CONTROLLER - trying to drag candy ingredient");
        Ray ray = stationCamera.ScreenPointToRay(m_handler.PointerPosition);
        if (!dragPlane.Raycast(ray, out float distance)) return;

        Vector3 target = ray.GetPoint(distance) + grabOffset;

        target = dragZone.ClosestPoint(target);

        held.position = target;
    }

    void Drop()
    {
        Debug.Log("CANDY CONTROLLER - try to drop");
        if (heldRb != null)
        {
            heldRb.isKinematic = false;  // let it fall onto the table
            heldRb.linearVelocity = Vector3.zero;
        }
        held = null;
        heldRb = null;
    }
    #endregion
}
