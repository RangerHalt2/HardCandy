using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "CandyItem/Recipe Book")]
public class CandyRecipeBook_ScriptableObjects : ScriptableObject
{
    public List<CandyRecipe_ScriptableObjects> Recipes = new List<CandyRecipe_ScriptableObjects>();

    private Dictionary<IngredientKey, CandyRecipe_ScriptableObjects> lookup;

    private void OnEnable() => lookup = null;
    private void OnValidate() => lookup = null;

    public bool TryFindRecipe(IEnumerable<CandyItem_ScriptableObjects> ingredients, out CandyRecipe_ScriptableObjects recipe)
    {
        if (lookup == null) BuildLookup();
        return lookup.TryGetValue(new IngredientKey(ingredients), out recipe);
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<IngredientKey, CandyRecipe_ScriptableObjects>();

        foreach (CandyRecipe_ScriptableObjects recipe in Recipes)
        {
            if (recipe == null) continue;

            IngredientKey key = new IngredientKey(recipe.Ingredients);
            if (key.IsEmpty)
            {
                Debug.LogWarning($"CANDY RECIPE BOOK - {recipe.name} has no ingredients; skipping.");
                continue;
            }

            if (lookup.TryGetValue(key, out CandyRecipe_ScriptableObjects existing))
            {
                Debug.LogWarning($"CANDY RECIPE BOOK - {recipe.name} uses the same ingredients as {existing.name}; skipping {recipe.name}.");
                continue;
            }

            lookup.Add(key, recipe);
        }
    }

    private sealed class IngredientKey : IEquatable<IngredientKey>
    {
        private readonly Dictionary<CandyItem_ScriptableObjects, int> counts = new Dictionary<CandyItem_ScriptableObjects, int>();
        private readonly int hash;

        public bool IsEmpty => counts.Count == 0;

        public IngredientKey(IEnumerable<CandyItem_ScriptableObjects> ingredients)
        {
            if (ingredients != null)
            {
                foreach (CandyItem_ScriptableObjects ingredient in ingredients)
                {
                    if (ingredient == null) continue;
                    counts.TryGetValue(ingredient, out int count);
                    counts[ingredient] = count + 1;
                }
            }

            unchecked
            {
                foreach (KeyValuePair<CandyItem_ScriptableObjects, int> pair in counts)
                {
                    hash += HashCode.Combine(pair.Key, pair.Value);
                }
            }
        }

        public bool Equals(IngredientKey other)
        {
            if (other == null || other.counts.Count != counts.Count) return false;

            foreach (KeyValuePair<CandyItem_ScriptableObjects, int> pair in counts)
            {
                if (!other.counts.TryGetValue(pair.Key, out int otherCount) || otherCount != pair.Value) return false;
            }
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as IngredientKey);
        public override int GetHashCode() => hash;
    }
}
