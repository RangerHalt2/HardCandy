using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{

    [SerializeField] private TextMeshProUGUI name_text_box;
    [SerializeField] private TextMeshProUGUI dialogue_text;
    [SerializeField] private Button continue_button;

    [SerializeField] private Canvas dialogue_canvas; //This will store the canvas that all the dialogue text shows up in
    [SerializeField] private Canvas game_canvas; //This will store any canvases that the game might use that need to be hidden.

    [SerializeField] private Canvas[] choice_panels;
    [SerializeField] private TextMeshProUGUI[] choice_text;

    private Button[] choice_buttons;

    private bool isActive = false;

    private Dialogue currentDialogue;
    private int currentLineIndex = 0;
    private bool isTyping = false;
    private string fallbackSpeakerName;
    private Coroutine typingCoroutine;

    private InputHandler input_manager;
    [HideInInspector] public IDialogueOutcome outcome;

    [HideInInspector] public bool isManuallyContinuing = true;

    //For DialogueAudio and anything else that wants to react to dialogue
    public event System.Action<DialogueLine, string> LineStarted;   //the line, and the speaker name shown for it
    public event System.Action<char> LetterTyped;
    public event System.Action DialogueEnded;

    private static DialogueManager instance;

    public static bool IsDialogueActive => instance != null && instance.isActive;

    private void Awake()
    {
        //Only one manager should run. A second one waking up later (e.g. on the dialogue canvas when it gets shown) would hide the dialogue in its Start
        if (instance != null && instance != this)
        {
            enabled = false;
            return;
        }
        instance = this;
    }

    private void Start()
    {
        input_manager = GameObject.FindAnyObjectByType<InputHandler>();
        choice_buttons = new Button[choice_panels.Length];
        for (int i = 0; i < choice_panels.Length; i++)
        {
            Button btn = choice_panels[i].GetComponentInChildren<Button>();
            choice_buttons[i] = btn;
        }
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        Debug.Log($"Found {canvases.Length} canvases");
        foreach (Canvas c in canvases)
            Debug.Log($"  '{c.name}' (active: {c.gameObject.activeInHierarchy})", c);

        game_canvas = null;
        foreach (Canvas c in canvases)
        {
            if (c.name == "GameCanvas") { game_canvas = c; break; }
        }
        Debug.Log("game_canvas = " + (game_canvas != null ? game_canvas.name : "NULL"));
        dialogue_canvas.enabled = false;
    }

    private void Update()
    {
        if(input_manager.ClickTriggered && isManuallyContinuing && isActive)
        {
            input_manager.ClickTriggered = false;
            if(isActive)
                DisplayNextSentence();
        }
    }

    public void StartDialogue(Dialogue dialog) => StartDialogue(dialog, null);

    public void StartDialogue(Dialogue dialog, string speakerName)
    {
        fallbackSpeakerName = speakerName;
        isActive = true;
        dialogue_canvas.gameObject.SetActive(true);
        dialogue_canvas.enabled = true;
        game_canvas.gameObject.SetActive(false);
        currentDialogue = dialog;
        currentLineIndex = 0;

        PlayerController pc = GameObject.FindAnyObjectByType<PlayerController>();
        pc.blockInputs = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisplayLine();
    }

    private void DisplayLine()
    {
        if(currentLineIndex >= currentDialogue.lines.Length)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = currentDialogue.lines[currentLineIndex];
        name_text_box.text = string.IsNullOrEmpty(line.speakerName) ? fallbackSpeakerName : line.speakerName;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        LineStarted?.Invoke(line, name_text_box.text);
        typingCoroutine = StartCoroutine(TypeSentence(line.sentence));

        foreach (var panel in choice_panels)
        {
            panel.gameObject.SetActive(false);
        }

        bool hasChoices = line.choices != null && line.choices.Length > 0;
        if(continue_button != null)
            continue_button.gameObject.SetActive(!hasChoices);

        if (hasChoices)
        {
            StartCoroutine(ShowChoicesDelayed(line));
        }


    }

    private IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        dialogue_text.text = "";

        foreach (char letter in sentence.ToCharArray())
        {
            dialogue_text.text += letter;
            LetterTyped?.Invoke(letter);
            yield return new WaitForSeconds(0.02f); //Speed of typing
        }
        isTyping = false;
    }

    IEnumerator ShowChoicesDelayed(DialogueLine line)
    {
        while (isTyping)
        {
            yield return null;
        }

        for (int i = 0; i < choice_panels.Length; i++)
        {
            if (i < line.choices.Length)
            {
                choice_panels[i].gameObject.SetActive(true);
                choice_text[i].text = line.choices[i].choiceText;

                choice_buttons[i].onClick.RemoveAllListeners();


                DialogueChoice currentChoice = line.choices[i];
                int nextIndex = line.choices[i].nextLineIndex;

                choice_buttons[i].onClick.AddListener(() =>
                {
                    OnChoicesSelected(currentChoice);
                    //currentLineIndex = nextIndex;
                });
            }

            else
            {
                choice_panels[i].gameObject.SetActive(false);
            }
        }
    }


    private void DisplayNextSentence()
    {
        //This, contrary to the function name, will just finish the typing and skip the typing just making the text show for the sentence but not actually show the next sentence.
        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            dialogue_text.text = currentDialogue.lines[currentLineIndex].sentence;
            isTyping = false;
            return;
        }

        DialogueLine line = currentDialogue.lines[currentLineIndex];

        if (line.choices == null || line.choices.Length == 0)
        {
            if (line.nextLineIndex != -1)
            {
                currentLineIndex = line.nextLineIndex;
                DisplayLine();
            }
            else
            {
                EndDialogue();
            }
        }

    }


    void OnChoicesSelected(DialogueChoice choice)
    {
        if (choice.nextLineIndex >= 0)
        {
            currentLineIndex = choice.nextLineIndex;
            DisplayLine();
        }
        else
        {
            EndDialogue();
        }
    }

    private void EndDialogue()
    {
        Debug.Log("DIALOGUE MANAGER - ending the dialogue");
        bool shouldOutcome = currentDialogue.lines[currentLineIndex].outcome;
        string outcomeKey = currentDialogue.lines[currentLineIndex].outcomeKey;
        dialogue_canvas.gameObject.SetActive(false);
        game_canvas.gameObject.SetActive(true);
        isActive = false;

        PlayerController pc = GameObject.FindAnyObjectByType<PlayerController>();
        pc.blockInputs = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        DialogueEnded?.Invoke();

        if(shouldOutcome)
            HandleDialogueOutcome(outcomeKey);

        return;
    }

    public void HandleDialogueOutcome() => HandleDialogueOutcome(null);

    public void HandleDialogueOutcome(string outcomeKey)
    {
        IDialogueOutcome target = outcome;

        if (!string.IsNullOrEmpty(outcomeKey) && outcome is Component owner)
        {
            target = null;
            foreach (IKeyedDialogueOutcome keyed in owner.GetComponents<IKeyedDialogueOutcome>())
            {
                if (keyed.OutcomeKey == outcomeKey)
                {
                    target = keyed;
                    break;
                }
            }
        }

        if(target == null)
        {
            Debug.LogWarning($"DIALOGUE MANAGER - no outcome found (key: '{outcomeKey}'); returning.");
            return;
        }
        target.Execute();
    }

    public Dialogue LoadDialogueFromJSON(TextAsset jsonFile)
    {
        return JsonUtility.FromJson<Dialogue>(jsonFile.text);
    }

}
