using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(menuName = "CandyItem/Trait Library")]
public class TraitLibrary_ScriptableObjects : ScriptableObject
{
    [SerializeField] private List<Traits_ScriptableObjects> traits = new List<Traits_ScriptableObjects>();

    public IReadOnlyList<Traits_ScriptableObjects> Traits => traits;

    public List<Traits_ScriptableObjects> GetShuffledTraits()
    {
        List<Traits_ScriptableObjects> result = new List<Traits_ScriptableObjects>();
        foreach (Traits_ScriptableObjects trait in traits)
        {
            if (trait != null) result.Add(trait);
        }

        for (int i = result.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }
        return result;
    }

#if UNITY_EDITOR
    private void Reset() => Refresh();

    [ContextMenu("Refresh Traits")]
    public void Refresh()
    {
        List<Traits_ScriptableObjects> found = new List<Traits_ScriptableObjects>();
        foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(Traits_ScriptableObjects)))
        {
            Traits_ScriptableObjects trait = AssetDatabase.LoadAssetAtPath<Traits_ScriptableObjects>(AssetDatabase.GUIDToAssetPath(guid));
            if (trait != null) found.Add(trait);
        }
        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        if (IsSameList(found)) return;

        traits = found;
        EditorUtility.SetDirty(this);
    }

    private bool IsSameList(List<Traits_ScriptableObjects> other)
    {
        if (other.Count != traits.Count) return false;
        for (int i = 0; i < other.Count; i++)
        {
            if (other[i] != traits[i]) return false;
        }
        return true;
    }

    private class LibraryWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!TouchesAssetFiles(imported) && !TouchesAssetFiles(deleted)) return;

            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(TraitLibrary_ScriptableObjects)))
            {
                TraitLibrary_ScriptableObjects library = AssetDatabase.LoadAssetAtPath<TraitLibrary_ScriptableObjects>(AssetDatabase.GUIDToAssetPath(guid));
                if (library != null) library.Refresh();
            }
        }

        private static bool TouchesAssetFiles(string[] paths)
        {
            foreach (string path in paths)
            {
                if (path.EndsWith(".asset")) return true;
            }
            return false;
        }
    }
#endif
}
