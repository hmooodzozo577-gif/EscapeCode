using System.Collections;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Central audio service (persistent). Master volume drives the AudioListener; music and sound
    /// effects have their own volumes. Music cross-fades with unscaled time so it keeps playing while paused.
    /// Missing clips are skipped silently so a broken reference can never crash the game.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int SfxVoices = 10;

        AudioLibrary library = new AudioLibrary();
        AudioSource[] voices;
        AudioSource musicA, musicB;
        int nextVoice;
        Music currentMusic = Music.None;
        float lastHoverTime = -1f;
        float musicFade = 1f;
        Coroutine fadeRoutine;

        public float MasterVolume => SaveManager.Data.masterVolume;
        public float MusicVolume => SaveManager.Data.musicVolume;
        public float SfxVolume => SaveManager.Data.sfxVolume;
        public AudioLibrary Library => library;
        public Music CurrentMusic => currentMusic;

        void Awake()
        {
            Instance = this;
            voices = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].ignoreListenerPause = true;
            }
            musicA = CreateMusicSource();
            musicB = CreateMusicSource();
        }

        AudioSource CreateMusicSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.ignoreListenerPause = true;
            s.priority = 0;
            return s;
        }

        public void Initialize(AudioLibrary lib)
        {
            library = lib ?? new AudioLibrary();
            ApplyVolumes();
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = MasterVolume;
            if (musicA != null) musicA.volume = MusicVolume * musicFade;
        }

        public void Play(Sfx sfx, float volume = 1f, float pitchJitter = 0f)
        {
            var clip = library.Get(sfx);
            if (clip == null || voices == null) return;
            if (sfx == Sfx.UIHover)
            {
                if (Time.unscaledTime - lastHoverTime < 0.06f) return;
                lastHoverTime = Time.unscaledTime;
            }
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = pitchJitter > 0f ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
            v.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
        }

        public void PlayMusic(Music music, float fadeSeconds = 0.8f)
        {
            if (music == currentMusic && musicA.isPlaying) return;
            currentMusic = music;
            var clip = library.Get(music);
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(CrossFade(clip, fadeSeconds));
        }

        IEnumerator CrossFade(AudioClip clip, float seconds)
        {
            // swap: B becomes the outgoing track, A the incoming one
            (musicA, musicB) = (musicB, musicA);
            float startOut = musicB.volume;
            if (clip != null)
            {
                musicA.clip = clip;
                musicA.volume = 0f;
                musicA.Play();
            }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = seconds > 0f ? Mathf.Clamp01(t / seconds) : 1f;
                musicFade = k;
                if (clip != null) musicA.volume = MusicVolume * k;
                musicB.volume = startOut * (1f - k);
                yield return null;
            }
            musicB.Stop();
            musicFade = 1f;
            if (clip != null) musicA.volume = MusicVolume;
            fadeRoutine = null;
        }

        /// <summary>Configures a looping world source (drone hum) to follow the SFX volume.</summary>
        public static float LoopVolume(float scale) => Instance != null ? Instance.SfxVolume * scale : scale;
    }
}
