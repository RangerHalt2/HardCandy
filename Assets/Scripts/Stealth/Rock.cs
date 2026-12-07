using UnityEngine;
using UnityEngine.Audio;

//Thrown by the player. The first time it hits something it shatters: every guard within noiseRadius goes to search where it landed,
//an optional shatter sound plays in 3D at that spot, and the rock is destroyed
[RequireComponent(typeof(Rigidbody))]
public class Rock : MonoBehaviour
{
    [Tooltip("Guards within this distance of the landing point will come and search it")]
    [SerializeField] private float noiseRadius = 10f;

    [Tooltip("Seconds before the rock is removed if it never hits anything")]
    [SerializeField] private float lifetime = 10f;

    [Header("Shatter Sound")]
    [Tooltip("One is picked at random each time. Leave empty for no sound; empty slots are skipped")]
    [SerializeField] private AudioClip[] shatterClips;
    [SerializeField] [Range(0f, 1f)] private float volume = 1f;
    [Tooltip("Random pitch range so repeated shatters don't sound identical")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.9f, 1.1f);
    [Tooltip("Full volume within this distance")]
    [SerializeField] private float minHearingDistance = 1f;
    [Tooltip("Silent beyond this distance")]
    [SerializeField] private float maxHearingDistance = 25f;
    [Tooltip("Optional mixer group, e.g. SFX")]
    [SerializeField] private AudioMixerGroup outputGroup;

    private bool hasLanded = false;

    public void Throw(Vector3 velocity, Collider thrower)
    {
        Collider ownCollider = GetComponent<Collider>();
        if (thrower != null && ownCollider != null) Physics.IgnoreCollision(ownCollider, thrower);
        GetComponent<Rigidbody>().linearVelocity = velocity;
        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasLanded) return;
        hasLanded = true;

        Vector3 landPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;

        foreach (GuardDetection guard in FindObjectsByType<GuardDetection>())
        {
            if (guard != null && Vector3.Distance(guard.transform.position, landPoint) <= noiseRadius)
                guard.HearNoise(landPoint);
        }

        PlayShatterSound(landPoint);
        Destroy(gameObject);
    }

    private void PlayShatterSound(Vector3 position)
    {
        AudioClip clip = PickClip();
        if (clip == null) return;

        GameObject soundObject = new GameObject("Rock Shatter Sound");
        soundObject.transform.position = position;

        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = Mathf.Max(0.01f, minHearingDistance);
        source.maxDistance = Mathf.Max(source.minDistance, maxHearingDistance);
        source.outputAudioMixerGroup = outputGroup;
        source.Play();

        Destroy(soundObject, clip.length / Mathf.Max(0.01f, source.pitch) + 0.1f);
    }

    private AudioClip PickClip()
    {
        if (shatterClips == null || shatterClips.Length == 0) return null;

        int start = Random.Range(0, shatterClips.Length);
        for (int i = 0; i < shatterClips.Length; i++)
        {
            AudioClip clip = shatterClips[(start + i) % shatterClips.Length];
            if (clip != null) return clip;
        }
        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}
