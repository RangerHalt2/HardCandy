using System.Collections;
using UnityEngine;

public class MeetupOutcome : MonoBehaviour, IKeyedDialogueOutcome
{
    [SerializeField] private string outcomeKey = "meetup";

    private InmateRoaming roaming;
    private CandyBuyerNPC buyer;

    public string OutcomeKey => outcomeKey;

    private void Start()
    {
        roaming = GetComponent<InmateRoaming>();
        buyer = GetComponent<CandyBuyerNPC>();
    }

    public void Execute()
    {
        if (roaming == null)
        {
            Debug.LogWarning("MEETUP OUTCOME - no InmateRoaming on this NPC; can't book a meetup.");
            return;
        }
        StartCoroutine(OpenPicker());
    }

    private IEnumerator OpenPicker()
    {
        yield return null;

        MeetupPickerUI picker = FindAnyObjectByType<MeetupPickerUI>(FindObjectsInactive.Include);
        if (picker == null)
        {
            Debug.LogError("MEETUP OUTCOME - no MeetupPickerUI in the scene.");
            yield break;
        }

        picker.Open(roaming, buyer != null ? buyer.npcName : name);
    }
}
