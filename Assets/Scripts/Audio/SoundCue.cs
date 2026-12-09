using System;
using UnityEngine;
using Random = UnityEngine.Random;

//A sound that can have a few variations. One clip is picked at random each time it plays, with a little random pitch
//so repeated sounds (footsteps, clicks) don't sound identical. Leave clips empty for no sound; empty slots are skipped
[Serializable]
public class SoundCue
{
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Random pitch range. Set both to 1 for no variation")]
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    public AudioClip PickClip()
    {
        if (clips == null || clips.Length == 0) return null;

        int start = Random.Range(0, clips.Length);
        for (int i = 0; i < clips.Length; i++)
        {
            AudioClip clip = clips[(start + i) % clips.Length];
            if (clip != null) return clip;
        }
        return null;
    }

    public float PickPitch()
    {
        return Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
    }

    //Plays on an existing source. Note: the pitch is set on the source, so it also changes any sound still playing on it
    public void Play(AudioSource source, float volumeScale = 1f, float pitchOffset = 0f)
    {
        if (source == null) return;
        AudioClip clip = PickClip();
        if (clip == null) return;

        source.pitch = PickPitch() + pitchOffset;
        source.PlayOneShot(clip, volume * volumeScale);
    }

    //Plays from a temporary object at a world position, e.g. for sounds that should come from where something happened
    public void PlayAt(Vector3 position, float spatialBlend = 1f, float maxDistance = 25f)
    {
        AudioClip clip = PickClip();
        if (clip == null) return;

        GameObject soundObject = new GameObject("One Shot Sound (" + clip.name + ")");
        soundObject.transform.position = position;

        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.pitch = PickPitch();
        source.spatialBlend = spatialBlend;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = Mathf.Max(1f, maxDistance);
        source.Play();

        UnityEngine.Object.Destroy(soundObject, clip.length / Mathf.Max(0.01f, source.pitch) + 0.1f);
    }

    //Gets an AudioSource on the object, adding a 2D or 3D one if there isn't one yet
    public static AudioSource GetOrAddSource(GameObject owner, float spatialBlend)
    {
        AudioSource source = owner.GetComponent<AudioSource>();
        if (source != null) return source;

        source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatialBlend;
        return source;
    }
}
