using UnityEngine;

public enum IngredientType
{
    Base,
    Enhancer,
    Topping
}

[CreateAssetMenu(menuName = "CandyItem/Ingredient")]
public class CandyItem_ScriptableObjects : ScriptableObject
{
    public string IngredientName;

    [Tooltip("What role this ingredient plays in a recipe.")]
    public IngredientType Type = IngredientType.Base;

    [Tooltip("Name the candy uses when this ingredient is its base. Leave empty to use Ingredient Name.")]
    public string BaseCandyName;

    public Traits_ScriptableObjects[] IngredientTraits;

    public Mesh model;
}
