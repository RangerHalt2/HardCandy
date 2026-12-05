using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//Shop panel for the SmugglingComputer. Spawns one button per listing showing name, traits, price and delivery time
public class SmugglingShopUI : MonoBehaviour
{
    [Tooltip("Parent the listing buttons are spawned under (e.g. a Vertical Layout Group)")]
    [SerializeField] private RectTransform listParent;

    [Tooltip("A Button with a TextMeshProUGUI child")]
    [SerializeField] private Button listingButtonPrefab;

    [Tooltip("Optional text for feedback like 'Ordered!' or 'Not enough money'")]
    [SerializeField] private TextMeshProUGUI statusText;

    private readonly List<Button> spawnedButtons = new List<Button>();
    private SmugglingComputer computer;
    private PlayerController pc;

    public void Open(SmugglingComputer source)
    {
        computer = source;
        gameObject.SetActive(true);

        ClearButtons();
        foreach (SmuggleListing listing in computer.Listings)
        {
            if (listing.ingredient == null) continue;

            Button button = Instantiate(listingButtonPrefab, listParent);
            button.GetComponentInChildren<TextMeshProUGUI>().text = Describe(listing);
            button.onClick.AddListener(() => Buy(listing));
            spawnedButtons.Add(button);
        }
        if (statusText != null) statusText.text = "";

        SetPlayerLocked(true);
    }

    public void Close()
    {
        ClearButtons();
        SetPlayerLocked(false);
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void Buy(SmuggleListing listing)
    {
        bool bought = computer.TryBuy(listing);
        if (statusText == null) return;

        statusText.text = bought
            ? $"Ordered {GetName(listing)}. Arrives {FormatHour(listing.deliveryStartHour)} - {FormatHour(listing.deliveryEndHour)}"
            : "Not enough money";
    }

    private string Describe(SmuggleListing listing)
    {
        List<string> traits = new List<string>();
        CandyItem_ScriptableObjects item = listing.ingredient.candyIngredient;
        if (item != null && item.IngredientTraits != null)
        {
            foreach (Traits_ScriptableObjects trait in item.IngredientTraits)
                if (trait != null) traits.Add(trait.TraitName);
        }

        string traitText = traits.Count > 0 ? string.Join(", ", traits) : "None";
        return $"{GetName(listing)} - ${listing.Price}\nTraits: {traitText}";
    }

    private string GetName(SmuggleListing listing)
    {
        CandyItem_ScriptableObjects item = listing.ingredient.candyIngredient;
        return item != null && !string.IsNullOrEmpty(item.IngredientName) ? item.IngredientName : listing.ingredient.name;
    }

    private string FormatHour(float hour)
    {
        int h = Mathf.FloorToInt(hour);
        int m = Mathf.FloorToInt((hour - h) * 60f);
        return $"{h:00}:{m:00}";
    }

    private void ClearButtons()
    {
        foreach (Button b in spawnedButtons) if (b != null) Destroy(b.gameObject);
        spawnedButtons.Clear();
    }

    private void SetPlayerLocked(bool locked)
    {
        if (pc == null) pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.blockInputs = locked;

        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;

        //stops the ESC that closes the shop from also opening the pause menu
        if (PauseController.instance != null) PauseController.instance.canPause = !locked;

        InteractionPrompt prompt = FindAnyObjectByType<InteractionPrompt>();
        if (prompt != null)
        {
            prompt.canShowPrompt = !locked;
            if (locked) prompt.TogglePrompt();
            else prompt.lastCollider = null;
        }
    }
}
