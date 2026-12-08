using UnityEngine;

//Goes next to the DialogueManager. Plays a short "talking" blip every few letters while text types out, pitched a little
//differently per speaker so characters sound distinct. If a line has its own voiceClip, that plays instead of the blips
[RequireComponent(typeof(DialogueManager))]
public class DialogueAudio : MonoBehaviour
{
    [SerializeField] private SoundCue typingBlip = new SoundCue();
    [Tooltip("Play a blip every this many letters (spaces and punctuation are skipped)")]
    [SerializeField, Min(1)] private int lettersPerBlip = 2;
    [Tooltip("How far each speaker's blips can be pitched up or down from normal")]
    [SerializeField, Range(0f, 0.5f)] private float speakerPitchSpread = 0.2f;
    [SerializeField, Range(0f, 1f)] private float voiceVolume = 1f;

    private DialogueManager manager;
    private AudioSource blipSource;
    private AudioSource voiceSource;

    private bool lineHasVoice;
    private float speakerPitch;
    private int lettersSinceBlip;

    private void Awake()
    {
        manager = GetComponent<DialogueManager>();
        blipSource = SoundCue.GetOrAddSource(gameObject, 0f);

        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.playOnAwake = false;
        voiceSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        manager.LineStarted += OnLineStarted;
        manager.LetterTyped += OnLetterTyped;
        manager.DialogueEnded += OnDialogueEnded;
    }

    private void OnDisable()
    {
        manager.LineStarted -= OnLineStarted;
        manager.LetterTyped -= OnLetterTyped;
        manager.DialogueEnded -= OnDialogueEnded;
    }

    private void OnLineStarted(DialogueLine line, string speakerName)
    {
        voiceSource.Stop();
        lettersSinceBlip = lettersPerBlip;   //blip on the first letter
        speakerPitch = SpeakerPitch(speakerName);

        lineHasVoice = line != null && line.voiceClip != null;
        if (lineHasVoice)
        {
            voiceSource.clip = line.voiceClip;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
        }
    }

    private void OnLetterTyped(char letter)
    {
        if (lineHasVoice || !char.IsLetterOrDigit(letter)) return;

        lettersSinceBlip++;
        if (lettersSinceBlip < lettersPerBlip) return;

        lettersSinceBlip = 0;
        typingBlip.Play(blipSource, 1f, speakerPitch);
    }

    private void OnDialogueEnded() => voiceSource.Stop();

    //Same name always gives the same offset. string.GetHashCode can change between runs, so hash it by hand
    private float SpeakerPitch(string speakerName)
    {
        if (string.IsNullOrEmpty(speakerName)) return 0f;

        int hash = 17;
        foreach (char c in speakerName) hash = hash * 31 + c;

        float t = (hash & 0xFFFF) / 65535f;   //0 to 1
        return Mathf.Lerp(-speakerPitchSpread, speakerPitchSpread, t);
    }
}
