using UnityEngine;

//Goes on a guard next to GuardDetection. Plays in 3D from the guard: a "huh?" sound when it first starts getting
//suspicious, an alarm sting when it spots the player, and a sound when it hears a thrown rock
[RequireComponent(typeof(GuardDetection))]
public class GuardAudio : MonoBehaviour
{
    [SerializeField] private SoundCue suspicious = new SoundCue();
    [SerializeField] private SoundCue spotted = new SoundCue();
    [SerializeField] private SoundCue heardNoise = new SoundCue();

    [Tooltip("Seconds before the suspicious sound can play again, so it doesn't spam when the player pops in and out of view")]
    [SerializeField] private float suspiciousCooldown = 4f;
    [Tooltip("Silent beyond this distance")]
    [SerializeField] private float maxHearingDistance = 20f;

    private GuardDetection detection;
    private AudioSource source;
    private bool wasSuspicious;
    private float nextSuspiciousTime;

    private void Awake()
    {
        detection = GetComponent<GuardDetection>();
        source = SoundCue.GetOrAddSource(gameObject, 1f);
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = maxHearingDistance;
    }

    private void OnEnable()
    {
        detection.onSpotted.AddListener(OnSpotted);
        detection.onHeardNoise.AddListener(OnHeardNoise);
    }

    private void OnDisable()
    {
        detection.onSpotted.RemoveListener(OnSpotted);
        detection.onHeardNoise.RemoveListener(OnHeardNoise);
    }

    private void Update()
    {
        bool isSuspicious = detection.Suspicion > 0f && !detection.IsAlerted;
        if (isSuspicious && !wasSuspicious && Time.time >= nextSuspiciousTime)
        {
            suspicious.Play(source);
            nextSuspiciousTime = Time.time + suspiciousCooldown;
        }
        wasSuspicious = detection.Suspicion > 0f;
    }

    private void OnSpotted(Transform player) => spotted.Play(source);
    private void OnHeardNoise(Vector3 position) => heardNoise.Play(source);
}
