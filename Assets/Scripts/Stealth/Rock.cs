using UnityEngine;

//Thrown by the player. The first time it hits something, every guard within noiseRadius goes to search where it landed
[RequireComponent(typeof(Rigidbody))]
public class Rock : MonoBehaviour
{
    [Tooltip("Guards within this distance of the landing point will come and search it")]
    [SerializeField] private float noiseRadius = 10f;

    [Tooltip("Seconds before the rock is removed after being thrown")]
    [SerializeField] private float lifetime = 10f;

    private bool hasLanded = false;

    public void Throw(Vector3 velocity, Collider thrower)
    {
        if (thrower != null) Physics.IgnoreCollision(GetComponent<Collider>(), thrower);
        GetComponent<Rigidbody>().linearVelocity = velocity;
        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasLanded) return;
        hasLanded = true;

        Vector3 landPoint = transform.position;
        foreach (GuardDetection guard in FindObjectsByType<GuardDetection>())
        {
            if (Vector3.Distance(guard.transform.position, landPoint) <= noiseRadius)
                guard.HearNoise(landPoint);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}
