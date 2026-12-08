using System.Collections;
using UnityEngine;

//Plays one looping music track, fading in when it starts. Keeps playing while the game is paused
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float volume = 0.4f;
    [SerializeField] private float fadeInSeconds = 2f;

    private AudioSource source;
    private Coroutine fade;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = music;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
    }

    private void Start()
    {
        if (music == null) return;
        source.volume = 0f;
        source.Play();
        FadeTo(volume, fadeInSeconds);
    }

    public void FadeOut(float seconds) => FadeTo(0f, seconds);

    private void FadeTo(float target, float seconds)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade(target, seconds));
    }

    private IEnumerator Fade(float target, float seconds)
    {
        float start = source.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        source.volume = target;
        if (target <= 0f) source.Stop();
    }
}
