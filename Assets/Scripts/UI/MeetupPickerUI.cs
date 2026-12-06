using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MeetupPickerUI : MonoBehaviour
{
    private class PlaceOption
    {
        public string Label;
        public Zone Zone;
        public MeetingPoint Spot;
    }

    [Header("Widgets")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TMP_Dropdown placeDropdown;
    [SerializeField] private TMP_Dropdown timeDropdown;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TextMeshProUGUI responseText;

    [Header("Options")]
    [Tooltip("Spacing between selectable meetup times, in in-game minutes.")]
    [SerializeField] private int minuteStep = 60;
    [Tooltip("Real seconds the NPC's answer stays on screen before the panel closes after agreeing.")]
    [SerializeField] private float closeDelaySeconds = 1.5f;

    [Header("Responses")]
    [SerializeField] private string agreedLine = "Deal. {0}, {1}. Don't be late.";
    [SerializeField] private string prohibitedLine = "No way I'm going there.";
    [SerializeField] private string curfewLine = "Lights out by then.";
    [SerializeField] private string unreachableLine = "Can't get there from here.";
    [SerializeField] private string noSpotLine = "Where's that even supposed to be?";

    private readonly List<PlaceOption> places = new List<PlaceOption>();
    private readonly List<float> hours = new List<float>();
    private InmateRoaming target;
    private PlayerController player;
    private Coroutine closeRoutine;

    private void Awake()
    {
        confirmButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(Close);
    }

    public void Open(InmateRoaming npc, string npcName)
    {
        target = npc;
        gameObject.SetActive(true);

        if (closeRoutine != null) StopCoroutine(closeRoutine);
        closeRoutine = null;

        if (titleText != null) titleText.text = $"Meet up with {npcName}";
        if (responseText != null) responseText.text = string.Empty;
        confirmButton.interactable = true;

        BuildPlaces();
        BuildTimes();

        InteractionPrompt prompt = FindAnyObjectByType<InteractionPrompt>();
        if (prompt != null)
        {
            prompt.canShowPrompt = false;
            prompt.TogglePrompt();
        }

        player = FindAnyObjectByType<PlayerController>();
        if (player != null) player.blockInputs = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (closeRoutine != null) StopCoroutine(closeRoutine);
        closeRoutine = null;
        target = null;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (player != null) player.blockInputs = false;

        InteractionPrompt prompt = FindAnyObjectByType<InteractionPrompt>();
        if (prompt != null)
        {
            prompt.canShowPrompt = true;
            prompt.lastCollider = null;
        }

        gameObject.SetActive(false);
    }

    private void Confirm()
    {
        if (target == null || places.Count == 0 || hours.Count == 0) return;

        PlaceOption place = places[placeDropdown.value];
        float hour = hours[timeDropdown.value];

        MeetupResponse response = place.Spot != null
            ? target.RequestMeetup(hour, place.Spot)
            : target.RequestMeetup(hour, place.Zone);

        if (responseText != null) responseText.text = GetLine(response, place, hour);

        if (response == MeetupResponse.Agreed)
        {
            confirmButton.interactable = false;
            closeRoutine = StartCoroutine(CloseAfterDelay());
        }
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(closeDelaySeconds);
        Close();
    }

    private string GetLine(MeetupResponse response, PlaceOption place, float hour)
    {
        switch (response)
        {
            case MeetupResponse.Agreed: return string.Format(agreedLine, place.Label, FormatHour(hour));
            case MeetupResponse.ProhibitedLocation: return prohibitedLine;
            case MeetupResponse.DuringCurfew: return curfewLine;
            case MeetupResponse.Unreachable: return unreachableLine;
            default: return noSpotLine;
        }
    }

    private void BuildPlaces()
    {
        places.Clear();

        Dictionary<ZoneType, int> typeCounts = new Dictionary<ZoneType, int>();
        foreach (Zone zone in ZoneRegistry.All)
        {
            if (!IsOfferable(zone)) continue;
            typeCounts[zone.Type] = typeCounts.TryGetValue(zone.Type, out int count) ? count + 1 : 1;
        }

        foreach (Zone zone in ZoneRegistry.All)
        {
            if (!IsOfferable(zone)) continue;

            string label = typeCounts[zone.Type] > 1 ? $"{PrettyName(zone.Type)} ({zone.name})" : PrettyName(zone.Type);
            places.Add(new PlaceOption { Label = WithAccessTag(label, zone.Access), Zone = zone });
        }

        foreach (MeetingPoint spot in MeetingPoint.All)
        {
            Zone zone = spot.Zone;
            ZoneAccess access = zone != null ? zone.Access : ZoneAccess.Unrestricted;
            places.Add(new PlaceOption { Label = WithAccessTag(spot.DisplayName, access), Spot = spot });
        }

        placeDropdown.ClearOptions();
        List<string> labels = new List<string>();
        foreach (PlaceOption place in places) labels.Add(place.Label);
        placeDropdown.AddOptions(labels);
        placeDropdown.value = 0;
        placeDropdown.RefreshShownValue();
    }

    private void BuildTimes()
    {
        hours.Clear();

        int step = Mathf.Clamp(minuteStep, 5, 24 * 60);
        float stepHours = step / 60f;
        float now = GameTime.Hour;
        float first = Mathf.Ceil(now / stepHours) * stepHours;
        if (first - now < 0.01f) first += stepHours;

        List<string> labels = new List<string>();
        int count = Mathf.FloorToInt(24f / stepHours);
        for (int i = 0; i < count; i++)
        {
            float hour = Mathf.Repeat(first + i * stepHours, 24f);
            float hoursAway = Mathf.Repeat(hour - now, 24f);

            hours.Add(hour);
            labels.Add($"{FormatHour(hour)}  (in {FormatDuration(hoursAway)})");
        }

        timeDropdown.ClearOptions();
        timeDropdown.AddOptions(labels);
        timeDropdown.value = 0;
        timeDropdown.RefreshShownValue();
    }

    private static bool IsOfferable(Zone zone)
    {
        return zone.Type != ZoneType.Cell;
    }

    private static string WithAccessTag(string label, ZoneAccess access)
    {
        if (access == ZoneAccess.Restricted) return $"{label} (Restricted)";
        if (access == ZoneAccess.Prohibited) return $"{label} (Prohibited)";
        return label;
    }

    private static string PrettyName(ZoneType type)
    {
        return type == ZoneType.DiningHall ? "Dining Hall" : type.ToString();
    }

    private static string FormatHour(float hour)
    {
        int totalMinutes = Mathf.RoundToInt(hour * 60f) % (24 * 60);
        return $"{totalMinutes / 60:00}:{totalMinutes % 60:00}";
    }

    private static string FormatDuration(float hours)
    {
        int totalMinutes = Mathf.RoundToInt(hours * 60f);
        int h = totalMinutes / 60;
        int m = totalMinutes % 60;
        if (h == 0) return $"{m}m";
        return m == 0 ? $"{h}h" : $"{h}h {m}m";
    }
}
