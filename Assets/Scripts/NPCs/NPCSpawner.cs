using System.Collections.Generic;
using UnityEngine;

public class NPCSpawner : MonoBehaviour
{
    [SerializeField] private CandyBuyerNPC npcPrefab;

    [Tooltip("How many inmates to spawn. Capped by the free beds across all cells.")]
    [Min(0)]
    [SerializeField] private int npcCount = 10;

    [Header("Schedule")]
    [Tooltip("Shared by every inmate. Leave empty to use the built-in default schedule.")]
    [SerializeField] private InmateSchedule_ScriptableObjects schedule;

    [Tooltip("How much each inmate's zone preferences differ from the schedule. 0 = identical, 0.5 = each zone weight scaled by 0.5x to 1.5x.")]
    [Range(0f, 1f)]
    [SerializeField] private float zonePreferenceVariance = 0.5f;

    [Tooltip("How much each inmate's linger time differs from the schedule. 0 = identical, 0.3 = 0.7x to 1.3x.")]
    [Range(0f, 1f)]
    [SerializeField] private float lingerVariance = 0.3f;

    [Header("Tastes")]
    [Tooltip("Create > CandyItem > Trait Library. It fills itself with every trait asset in the project.")]
    [SerializeField] private TraitLibrary_ScriptableObjects traitLibrary;
    [Min(0)] [SerializeField] private int minFavoriteTraits = 1;
    [Min(0)] [SerializeField] private int maxFavoriteTraits = 2;
    [Min(0)] [SerializeField] private int minRefusedTraits = 0;
    [Min(0)] [SerializeField] private int maxRefusedTraits = 1;

    [Header("Names")]
    [Tooltip("Each inmate gets a different name from this list. If there are more inmates than names, names repeat with a number added.")]
    [SerializeField] private string[] inmateNames =
    {
        "Gus", "Marge", "Tony", "Dot", "Lou", "Sal", "Vinnie", "Frankie", "Butch", "Moose",
        "Rocco", "Earl", "Dutch", "Sully", "Mickey", "Hank", "Otis", "Ray", "Benny", "Clyde",
        "Jimmy", "Lefty", "Knuckles", "Doc", "Spider", "Tiny", "Ace", "Duke", "Red", "Skip",
        "Shorty", "Bones", "Slim", "Gator", "Pops", "Rusty", "Nico", "Mags", "Lena", "Rosie"
    };

    [Header("Random Setup")]

    [Tooltip("0 = nobody buys candy, 1 = everyone does")]
    [Range(0f, 1f)]
    [SerializeField] private float candyBuyerChance = 0.8f;

    private readonly List<string> unusedNames = new List<string>();
    private readonly Dictionary<string, int> nameUses = new Dictionary<string, int>();

    private void Start()
    {
        SpawnAll();
    }

    public void SpawnAll()
    {
        if (npcPrefab == null) return;

        int freeBeds = CellRegistry.FreeCapacity;
        int toSpawn = Mathf.Min(npcCount, freeBeds);

        if (toSpawn < npcCount)
            Debug.LogWarning($"NPC SPAWNER - asked for {npcCount} inmates but only {freeBeds} beds are free; spawning {toSpawn}.");

        for (int i = 0; i < toSpawn; i++)
        {
            Cell cell = CellRegistry.FindCellWithRoom();
            if (cell == null) break;
            SpawnNPC(cell);
        }
    }

    private CandyBuyerNPC SpawnNPC(Cell cell)
    {
        CandyBuyerNPC npc = Instantiate(npcPrefab, cell.transform.position, cell.transform.rotation);

        Inmate inmate = npc.GetComponent<Inmate>();
        if (inmate == null) inmate = npc.gameObject.AddComponent<Inmate>();
        inmate.AssignCell(cell);

        InmateRoaming roaming = npc.GetComponent<InmateRoaming>();
        if (roaming == null) roaming = npc.gameObject.AddComponent<InmateRoaming>();
        roaming.Initialize(schedule, zonePreferenceVariance, lingerVariance);
        roaming.PlaceAtStartingSpot();

        npc.npcName = NextName();
        npc.gameObject.name = $"Inmate - {npc.npcName}";

        RollTastes(npc);

        npc.isCandyBuyer = Random.value < candyBuyerChance;
        npc.isContact = false;

        return npc;
    }

    private void RollTastes(CandyBuyerNPC npc)
    {
        npc.favoriteTraits.Clear();
        npc.refusedTraits.Clear();

        if (traitLibrary == null)
        {
            Debug.LogWarning("NPC SPAWNER - no trait library assigned; inmates will have no favorite or refused traits.");
            return;
        }

        List<Traits_ScriptableObjects> pool = traitLibrary.GetShuffledTraits();

        int favorites = Mathf.Min(RollCount(minFavoriteTraits, maxFavoriteTraits), pool.Count);
        for (int i = 0; i < favorites; i++) npc.favoriteTraits.Add(pool[i]);

        int refused = Mathf.Min(RollCount(minRefusedTraits, maxRefusedTraits), pool.Count - favorites);
        for (int i = 0; i < refused; i++) npc.refusedTraits.Add(pool[favorites + i]);
    }

    private string NextName()
    {
        if (inmateNames == null || inmateNames.Length == 0) return "Inmate";

        if (unusedNames.Count == 0)
        {
            foreach (string inmateName in inmateNames)
            {
                if (!string.IsNullOrWhiteSpace(inmateName)) unusedNames.Add(inmateName.Trim());
            }
            if (unusedNames.Count == 0) return "Inmate";
        }

        int index = Random.Range(0, unusedNames.Count);
        string baseName = unusedNames[index];
        unusedNames.RemoveAt(index);

        int uses = nameUses.TryGetValue(baseName, out int count) ? count + 1 : 1;
        nameUses[baseName] = uses;
        return uses == 1 ? baseName : $"{baseName} {uses}";
    }

    private static int RollCount(int min, int max)
    {
        return Random.Range(min, Mathf.Max(min, max) + 1);
    }
}
