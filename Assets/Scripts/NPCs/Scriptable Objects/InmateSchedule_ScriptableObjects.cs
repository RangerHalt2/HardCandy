using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "NPC/Inmate Schedule")]
public class InmateSchedule_ScriptableObjects : ScriptableObject
{
    [Serializable]
    public class ZoneWeight
    {
        public ZoneType Zone;
        [Min(0f)] public float Weight = 1f;

        public ZoneWeight() { }

        public ZoneWeight(ZoneType zone, float weight)
        {
            Zone = zone;
            Weight = weight;
        }
    }

    [Serializable]
    public class ScheduleBlock
    {
        public string Label;
        [Range(0f, 24f)] public float StartHour;
        [Range(0f, 24f)] public float EndHour;
        public List<ZoneWeight> ZoneWeights = new List<ZoneWeight>();

        public bool Contains(float hour)
        {
            if (StartHour <= EndHour) return hour >= StartHour && hour < EndHour;
            return hour >= StartHour || hour < EndHour;
        }
    }

    [Header("Curfew")]
    [Range(0f, 24f)] public float CurfewHour = 21f;

    [Header("Linger Time (in-game minutes)")]
    [Min(0f)] public float MinLingerMinutes = 15f;
    [Min(0f)] public float MaxLingerMinutes = 45f;

    [Header("Meetups")]
    [Min(0f)] public float MeetupWaitHoursUnrestricted = 1f;
    [Min(0f)] public float MeetupWaitHoursRestricted = 0.25f;
    [Min(0f)] public float MeetupArriveEarlyMinutes = 10f;

    [Header("Timed Blocks")]
    public List<ScheduleBlock> Blocks = new List<ScheduleBlock>
    {
        Meal("Breakfast", 7f, 9f),
        Meal("Lunch", 11f, 13f),
        Meal("Dinner", 17f, 19f)
    };

    [Header("Free Time")]
    public List<ZoneWeight> FreeTimeWeights = new List<ZoneWeight>
    {
        new ZoneWeight(ZoneType.Commons, 60f),
        new ZoneWeight(ZoneType.Library, 30f),
        new ZoneWeight(ZoneType.DiningHall, 10f),
        new ZoneWeight(ZoneType.Showers, 10f),
        new ZoneWeight(ZoneType.HospitalWard, 5f)
    };

    private static InmateSchedule_ScriptableObjects defaultSchedule;

    public static InmateSchedule_ScriptableObjects Default
    {
        get
        {
            if (defaultSchedule == null)
            {
                defaultSchedule = CreateInstance<InmateSchedule_ScriptableObjects>();
                defaultSchedule.name = "Default Inmate Schedule";
            }
            return defaultSchedule;
        }
    }

    public IReadOnlyList<ZoneWeight> GetWeightsAt(float hour)
    {
        foreach (ScheduleBlock block in Blocks)
        {
            if (block.Contains(hour)) return block.ZoneWeights;
        }
        return FreeTimeWeights;
    }

    public bool IsCurfew(float hour, float wakeHour) => hour >= CurfewHour || hour < wakeHour;

    public float GetMeetupWaitHours(ZoneAccess access)
    {
        return access == ZoneAccess.Restricted ? MeetupWaitHoursRestricted : MeetupWaitHoursUnrestricted;
    }

    public float RollLingerHours()
    {
        float max = Mathf.Max(MinLingerMinutes, MaxLingerMinutes);
        return UnityEngine.Random.Range(MinLingerMinutes, max) / 60f;
    }

    private static ScheduleBlock Meal(string label, float start, float end)
    {
        return new ScheduleBlock
        {
            Label = label,
            StartHour = start,
            EndHour = end,
            ZoneWeights = new List<ZoneWeight>
            {
                new ZoneWeight(ZoneType.DiningHall, 80f),
                new ZoneWeight(ZoneType.Commons, 10f),
                new ZoneWeight(ZoneType.Library, 10f)
            }
        };
    }
}
