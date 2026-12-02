using UnityEngine;

namespace Shrodinger
{
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public bool HasMusic => menuMusic != null && gameMusic != null;
        public bool HasSfx => click != null && deny != null && cloneSpawn != null && cloneLost != null && spotted != null && dialogOpen != null && dialogClose != null;

        private const string MusicVolumeKey = "shrodinger.musicVolume";
        private const string EffectsVolumeKey = "shrodinger.effectsVolume";

        public float MusicVolume
        {
            get => musicSource.volume;
            set
            {
                musicSource.volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumeKey, musicSource.volume);
            }
        }

        public float EffectsVolume
        {
            get => sfxSource.volume;
            set
            {
                sfxSource.volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(EffectsVolumeKey, sfxSource.volume);
            }
        }

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioClip menuMusic;
        private AudioClip gameMusic;
        private AudioClip click;
        private AudioClip deny;
        private AudioClip cloneSpawn;
        private AudioClip cloneLost;
        private AudioClip spotted;
        private AudioClip dialogOpen;
        private AudioClip dialogClose;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.32f));
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsVolumeKey, 0.85f));

            menuMusic = Resources.Load<AudioClip>("game_music_1");
            gameMusic = Resources.Load<AudioClip>("game_music_2");
            click = Resources.Load<AudioClip>("ui_click");
            deny = Resources.Load<AudioClip>("deny");
            cloneSpawn = Resources.Load<AudioClip>("player_copied");
            cloneLost = Resources.Load<AudioClip>("player_uncopied");
            spotted = Resources.Load<AudioClip>("spotted");
            dialogOpen = Resources.Load<AudioClip>("ui_tutorial_window_open");
            dialogClose = Resources.Load<AudioClip>("ui_tutorial_window_close");
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayMenuMusic()
        {
            PlayMusic(menuMusic);
        }

        public void PlayGameMusic()
        {
            PlayMusic(gameMusic);
        }

        public void PlayClick()
        {
            PlaySfx(click);
        }

        public void PlayDeny()
        {
            PlaySfx(deny);
        }

        public void PlayCloneSpawn()
        {
            PlaySfx(cloneSpawn);
        }

        public void PlayCloneLost()
        {
            PlaySfx(cloneLost);
        }

        public void PlaySpotted()
        {
            PlaySfx(spotted);
        }

        public void PlayDialogOpen()
        {
            PlaySfx(dialogOpen);
        }

        public void PlayDialogClose()
        {
            PlaySfx(dialogClose);
        }

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || musicSource == null)
            {
                return;
            }

            if (musicSource.clip == clip && musicSource.isPlaying)
            {
                return;
            }

            musicSource.clip = clip;
            musicSource.Play();
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
