using System.Collections.Generic;
using UnityEngine;

public class IngredientSpawner : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject ingredient;
    [SerializeField] private Transform spawnPoint;

    [Header("Timed Spawning")]
    [Tooltip("Seconds between spawns. The timer only runs while there are fewer than Max Spawned ingredients waiting here")]
    [Min(0.1f)] [SerializeField] private float spawnInterval = 30f;
    [Tooltip("Most ingredients from this spawner that can be lying around un-picked-up at once")]
    [Min(1)] [SerializeField] private int maxSpawned = 3;
    [Tooltip("Spawn one straight away when the game starts")]
    [SerializeField] private bool spawnOnStart = true;
    [Tooltip("Random spread around the spawn point so ingredients don't spawn inside each other")]
    [Min(0f)] [SerializeField] private float scatterRadius = 0.15f;

    [Header("Manual Spawning")]
    [Tooltip("Let the player press interact on the spawner to spawn one (still limited by Max Spawned)")]
    [SerializeField] private bool allowManualSpawn = true;

    private readonly List<GameObject> waiting = new List<GameObject>();
    private float timer;
    private bool interactAllowed = true;

    public int WaitingCount
    {
        get
        {
            CleanUpWaiting();
            return waiting.Count;
        }
    }

    public bool HasRoom => WaitingCount < maxSpawned;

    #region Interactable Addressments
    public bool canInteract
    {
        get => interactAllowed && allowManualSpawn && HasRoom;
        set => interactAllowed = value;
    }

    public string[] denyText { get; set; }

    public void Interact()
    {
        if (!canInteract) return;
        SpawnIngredient();
    }
    #endregion

    private void Start()
    {
        timer = spawnInterval;
        if (spawnOnStart) SpawnIngredient();
    }

    private void Update()
    {
        if (!HasRoom)
        {
            timer = spawnInterval;
            return;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = spawnInterval;
        SpawnIngredient();
    }

    private GameObject SpawnIngredient()
    {
        if (ingredient == null || !HasRoom) return null;

        Transform point = spawnPoint != null ? spawnPoint : transform;
        Vector2 scatter = Random.insideUnitCircle * scatterRadius;
        Vector3 position = point.position + new Vector3(scatter.x, 0f, scatter.y);

        GameObject spawned = Instantiate(ingredient, position, Quaternion.identity);
        waiting.Add(spawned);
        return spawned;
    }

    private void CleanUpWaiting()
    {
        waiting.RemoveAll(item => item == null || item.transform.parent != null || !item.activeInHierarchy);
    }
}
