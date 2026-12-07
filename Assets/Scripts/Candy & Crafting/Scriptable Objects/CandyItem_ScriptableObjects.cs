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

    [Tooltip("Guards confiscate this ingredient in a shakedown. Candy made with it is contraband too.")]
    public bool IsContraband;

    [Header("Model")]
    [Tooltip("The ingredient's model (drag in the FBX or a prefab). It's added as a child of the ingredient and replaces the placeholder mesh.")]
    public GameObject ModelPrefab;
    [Tooltip("Position of the model relative to the ingredient")]
    public Vector3 ModelOffset;
    [Tooltip("Rotation of the model relative to the ingredient, in degrees")]
    public Vector3 ModelRotation;
    [Tooltip("Multiplies the model's own size")]
    [Min(0.001f)] public float ModelScale = 1f;

    [Tooltip("Old method: replaces the ingredient's own mesh. Only used when Model Prefab is empty.")]
    public Mesh model;
}
