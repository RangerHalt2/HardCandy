using UnityEngine;

public class ItemDisplayName : MonoBehaviour
{
    [Tooltip("Name shown on the HUD when this item is held. Overrides the candy or ingredient name if set")]
    [SerializeField] private string displayName;

    public string DisplayName => displayName;

    public static string For(GameObject item)
    {
        if (item == null) return string.Empty;

        ItemDisplayName custom = item.GetComponent<ItemDisplayName>();
        if (custom != null && !string.IsNullOrWhiteSpace(custom.displayName)) return custom.displayName;

        Candy candy = item.GetComponent<Candy>();
        if (candy != null && !string.IsNullOrWhiteSpace(candy.CandyName)) return candy.CandyName;

        CandyIngredient ingredient = item.GetComponent<CandyIngredient>();
        if (ingredient != null && ingredient.candyIngredient != null)
        {
            if (!string.IsNullOrWhiteSpace(ingredient.candyIngredient.IngredientName)) return ingredient.candyIngredient.IngredientName;
            return ingredient.candyIngredient.name;
        }

        return item.name.Replace("(Clone)", string.Empty).Trim();
    }
}
