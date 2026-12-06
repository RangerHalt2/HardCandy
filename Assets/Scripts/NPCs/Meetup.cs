using UnityEngine;

public enum MeetupResponse
{
    Agreed,
    ProhibitedLocation,
    DuringCurfew,
    Unreachable,
    NoValidSpot
}

public class Meetup
{
    public float StartTime { get; }
    public float EndTime { get; }
    public Vector3 Point { get; }
    public Zone Zone { get; }
    public MeetingPoint Spot { get; }

    public float StartHourOfDay => Mathf.Repeat(StartTime, 24f);

    public Meetup(float startTime, float endTime, Vector3 point, Zone zone, MeetingPoint spot)
    {
        StartTime = startTime;
        EndTime = endTime;
        Point = point;
        Zone = zone;
        Spot = spot;
    }
}
