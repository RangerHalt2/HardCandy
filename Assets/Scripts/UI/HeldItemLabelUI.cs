using TMPro;
using UnityEngine;

public class HeldItemLabelUI : MonoBehaviour
{
    [Tooltip("Leave empty to find the player's inventory automatically")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private TextMeshProUGUI label;

    [Tooltip("Shown when the selected hotbar slot is empty. Leave blank to hide the label instead")]
    [SerializeField] private string emptySlotText = "";

    [Tooltip("Seconds the name stays visible after switching items. 0 = always visible")]
    [Min(0f)] [SerializeField] private float hideAfterSeconds = 0f;
    [Tooltip("Seconds the name takes to fade out once Hide After Seconds has passed")]
    [Min(0f)] [SerializeField] private float fadeDuration = 0.5f;

    private GameObject lastItem;
    private string lastName;
    private int lastSlot = -1;
    private float shownAt;
    private Color baseColor;

    private void Awake()
    {
        if (label != null) baseColor = label.color;
    }

    private void OnEnable()
    {
        lastSlot = -1;
        lastItem = null;
        lastName = null;
    }

    private void Update()
    {
        if (label == null) return;
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory == null || inventory.inventory == null || inventory.Size == 0) return;

        int slot = Mathf.Clamp(inventory.selectedInventorySlot, 0, inventory.Size - 1);
        GameObject item = inventory.GetItem(slot);
        string itemName = item != null ? ItemDisplayName.For(item) : emptySlotText;

        if (slot != lastSlot || item != lastItem || itemName != lastName)
        {
            lastSlot = slot;
            lastItem = item;
            lastName = itemName;
            shownAt = Time.unscaledTime;

            label.text = itemName;
            label.enabled = !string.IsNullOrEmpty(itemName);
        }

        UpdateFade();
    }

    private void UpdateFade()
    {
        if (!label.enabled) return;

        float alpha = 1f;
        if (hideAfterSeconds > 0f)
        {
            float visibleFor = Time.unscaledTime - shownAt - hideAfterSeconds;
            if (visibleFor > 0f) alpha = fadeDuration > 0f ? 1f - Mathf.Clamp01(visibleFor / fadeDuration) : 0f;
        }

        Color color = baseColor;
        color.a = baseColor.a * alpha;
        label.color = color;
    }
}
