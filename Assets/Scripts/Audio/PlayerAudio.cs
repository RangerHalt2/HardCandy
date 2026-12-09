using UnityEngine;

//Goes on the Player next to PlayerController. Plays footsteps while walking (quieter when crouching, quicker when sprinting
//since more ground is covered), plus jump, land and throw sounds. Works it all out from the CharacterController,
//so PlayerController doesn't need to know about audio
[RequireComponent(typeof(PlayerController))]
public class PlayerAudio : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private SoundCue footsteps = new SoundCue();
    [SerializeField] private SoundCue jump = new SoundCue();
    [SerializeField] private SoundCue land = new SoundCue();
    [SerializeField] private SoundCue throwSound = new SoundCue();

    [Header("Footsteps")]
    [Tooltip("Metres walked between footstep sounds")]
    [SerializeField] private float stepDistance = 2f;
    [Tooltip("Slower than this (m/s) and no footsteps play")]
    [SerializeField] private float minStepSpeed = 0.5f;
    [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.35f;

    [Header("Landing")]
    [Tooltip("Must be falling at least this fast (m/s) to play the land sound, so stairs and small bumps stay quiet")]
    [SerializeField] private float minLandSpeed = 4f;

    private PlayerController player;
    private CharacterController characterController;
    private AudioSource source;

    private float distanceSinceStep;
    private bool wasGrounded = true;
    private float fallSpeed;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        characterController = GetComponent<CharacterController>();
        source = SoundCue.GetOrAddSource(gameObject, 0f);
    }

    private void OnEnable() => player.Threw += OnThrew;
    private void OnDisable() => player.Threw -= OnThrew;

    private void OnThrew() => throwSound.Play(source);

    private void Update()
    {
        //velocity keeps its last value when the player isn't moved (dialogue, crafting), so ignore it then
        if (player.blockInputs || characterController == null)
        {
            distanceSinceStep = 0f;
            return;
        }

        Vector3 velocity = characterController.velocity;
        bool grounded = characterController.isGrounded;

        if (!grounded)
        {
            if (wasGrounded && velocity.y > 1f) jump.Play(source);
            fallSpeed = Mathf.Max(fallSpeed, -velocity.y);
        }
        else if (!wasGrounded)
        {
            if (fallSpeed >= minLandSpeed) land.Play(source);
            fallSpeed = 0f;
            distanceSinceStep = 0f;
        }

        wasGrounded = grounded;
        if (grounded) UpdateFootsteps(velocity);
    }

    private void UpdateFootsteps(Vector3 velocity)
    {
        velocity.y = 0f;
        float speed = velocity.magnitude;
        if (speed < minStepSpeed)
        {
            //Start the next walk with a step part of the way in, so the first sound comes quickly
            distanceSinceStep = stepDistance * 0.5f;
            return;
        }

        distanceSinceStep += speed * Time.deltaTime;
        if (distanceSinceStep < stepDistance) return;

        distanceSinceStep = 0f;
        footsteps.Play(source, player.IsCrouching ? crouchVolume : 1f);
    }
}
