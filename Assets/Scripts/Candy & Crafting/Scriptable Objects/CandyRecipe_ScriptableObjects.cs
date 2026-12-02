using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "CandyItem/Recipe")]
public class CandyRecipe_ScriptableObjects : ScriptableObject
{
    public string CandyName;
    public List<CandyItem_ScriptableObjects> Ingredients = new List<CandyItem_ScriptableObjects>();
    public GameObject CandyPrefab;
}
