using UnityEngine;

public class Throwable : MonoBehaviour
{
    [Tooltip("What flies out of the player's hand. Leave empty to use the player's default rock.")]
    [SerializeField] private Rock projectilePrefab;

    [Tooltip("Remove this item from the inventory when it's thrown")]
    [SerializeField] private bool consumeOnThrow = true;

    public Rock ProjectilePrefab => projectilePrefab;
    public bool ConsumeOnThrow => consumeOnThrow;
}
