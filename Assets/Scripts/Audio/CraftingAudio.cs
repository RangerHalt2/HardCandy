using UnityEngine;

//Goes on the root of a crafting station. Finds the CandyController and every CraftingStep under it (including steps added
//later in a scene), then plays: a looping stir sound while stirring, a looping pour sound while pouring, a spill sound,
//a plop when an ingredient goes in the pot, a chime when a step is done and a jingle when the candy is made.
//Sounds are 2D since the player is looking right at the station while crafting
public class CraftingAudio : MonoBehaviour
{
    [Header("One Shots")]
    [SerializeField] private SoundCue ingredientAdded = new SoundCue();
    [SerializeField] private SoundCue stepCompleted = new SoundCue();
    [SerializeField] private SoundCue candyFinished = new SoundCue();
    [SerializeField] private SoundCue spill = new SoundCue();

    [Header("Loops")]
    [SerializeField] private AudioClip stirLoop;
    [SerializeField, Range(0f, 1f)] private float stirVolume = 0.7f;
    [SerializeField] private AudioClip pourLoop;
    [SerializeField, Range(0f, 1f)] private float pourVolume = 0.7f;
    [Tooltip("How fast loops fade in and out, in volume per second")]
    [SerializeField] private float loopFadeSpeed = 4f;

    private CandyController controller;
    private CraftingStep[] steps;
    private AudioSource oneShotSource;
    private AudioSource stirSource;
    private AudioSource pourSource;
    private bool wasSpilled;

    private void Awake()
    {
        controller = GetComponentInChildren<CandyController>(true);
        steps = GetComponentsInChildren<CraftingStep>(true);

        oneShotSource = SoundCue.GetOrAddSource(gameObject, 0f);
        stirSource = CreateLoopSource(stirLoop);
        pourSource = CreateLoopSource(pourLoop);
    }

    private AudioSource CreateLoopSource(AudioClip clip)
    {
        AudioSource loop = gameObject.AddComponent<AudioSource>();
        loop.clip = clip;
        loop.loop = true;
        loop.playOnAwake = false;
        loop.spatialBlend = 0f;
        loop.volume = 0f;
        return loop;
    }

    private void OnEnable()
    {
        if (controller != null)
        {
            controller.IngredientAdded += OnIngredientAdded;
            controller.CandyFinished += OnCandyFinished;
        }
        foreach (CraftingStep step in steps)
        {
            if (step != null) step.Completed += OnStepCompleted;
        }
    }

    private void OnDisable()
    {
        if (controller != null)
        {
            controller.IngredientAdded -= OnIngredientAdded;
            controller.CandyFinished -= OnCandyFinished;
        }
        foreach (CraftingStep step in steps)
        {
            if (step != null) step.Completed -= OnStepCompleted;
        }
    }

    private void OnIngredientAdded() => ingredientAdded.Play(oneShotSource);
    private void OnStepCompleted(CraftingStep step) => stepCompleted.Play(oneShotSource);
    private void OnCandyFinished() => candyFinished.Play(oneShotSource);

    private void Update()
    {
        bool stirring = false;
        bool pouring = false;
        bool spilled = false;

        foreach (CraftingStep step in steps)
        {
            if (step is StirStep stir && stir.IsStirring) stirring = true;
            if (step is PourStep pour && pour.IsRunning)
            {
                if (pour.IsPouring) pouring = true;
                if (pour.Spilled) spilled = true;
            }
        }

        if (spilled && !wasSpilled) spill.Play(oneShotSource);
        wasSpilled = spilled;

        FadeLoop(stirSource, stirring ? stirVolume : 0f);
        FadeLoop(pourSource, pouring ? pourVolume : 0f);
    }

    private void FadeLoop(AudioSource loop, float targetVolume)
    {
        if (loop.clip == null) return;

        loop.volume = Mathf.MoveTowards(loop.volume, targetVolume, loopFadeSpeed * Time.deltaTime);

        if (loop.volume > 0f && !loop.isPlaying) loop.Play();
        else if (loop.volume <= 0f && loop.isPlaying) loop.Stop();
    }
}
