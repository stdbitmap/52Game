using System.Collections.Generic;
using UnityEngine;

namespace Game.UnityUI
{
    public enum GameMusicCue
    {
        Menu,
        Map,
        Room,
        Battle,
        Ending
    }

    internal enum GameMusicStyle
    {
        Hard,
        Soft
    }

    public enum GameSoundCue
    {
        BattleIntro,
        QueueCard,
        ResolveTurn,
        ButtonClick,
        PickUpCard
    }

    /// <summary>配置本场景的循环 BGM 与一次性音效。地图、房间和战斗共用播放对象。</summary>
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        internal const string MusicVolumePreference = "52Game.MusicVolume";
        internal const string SoundVolumePreference = "52Game.SoundVolume";
        private const string MusicStylePreference = "52Game.MusicStyle";
        private const float MusicFadeDuration = 0.28f;
        [Header("BGM")]
        [SerializeField] private AudioClip menuMusic = null;
        [SerializeField] private AudioClip mapMusic = null;
        [SerializeField] private AudioClip roomMusic = null;
        [SerializeField] private AudioClip battleMusic = null;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;

        [Header("音效")]
        [SerializeField] private AudioClip battleIntroSound = null;
        [SerializeField] private AudioClip queueCardSound = null;
        [SerializeField] private AudioClip pickUpCardSound = null;
        [SerializeField] private AudioClip resolveTurnSound = null;
        [SerializeField] private AudioClip buttonClickSound = null;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

        private readonly Dictionary<GameSoundCue, AudioClip> _defaultSounds = new();
        private AudioClip _defaultMusic;
        private AudioClip _requestedMusic;
        private AudioSource _music;
        private AudioSource _effects;
        private float _musicGain;

        internal static GameMusicStyle MusicStyle
        {
            get => PlayerPrefs.GetInt(MusicStylePreference) == (int)GameMusicStyle.Soft
                ? GameMusicStyle.Soft : GameMusicStyle.Hard;
            set
            {
                PlayerPrefs.SetInt(MusicStylePreference, (int)value);
                PlayerPrefs.Save();
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                if (_music)
                {
                    _music.volume = musicVolume * _musicGain;
                }
            }
        }

        public float SoundVolume
        {
            get => soundVolume;
            set
            {
                soundVolume = Mathf.Clamp01(value);
                if (_effects)
                {
                    _effects.volume = soundVolume;
                }
            }
        }

        private void Awake()
        {
            MusicVolume = PlayerPrefs.GetFloat(MusicVolumePreference, musicVolume);
            SoundVolume = PlayerPrefs.GetFloat(SoundVolumePreference, soundVolume);
        }

        public void PlayMusic(GameMusicCue cue, string scenarioId = null)
        {
            // 地图可能在同对象的 OnEnable 中先请求音乐，此时音频组件的 OnEnable 尚未执行。
            if (!enabled || !gameObject.activeInHierarchy)
            {
                return;
            }

            // 同一剧本的路线、房间和战斗共用一首曲目，切换界面时继续播放。
            string track = cue switch
            {
                GameMusicCue.Menu => "menu",
                GameMusicCue.Ending => "ending",
                _ => scenarioId
            };
            var clip = string.IsNullOrEmpty(track) ? null : Resources.Load<AudioClip>($"Audio/Soundtrack/{MusicStyle}/{track}");
            if (!clip)
            {
                clip = cue switch
                {
                    GameMusicCue.Menu => menuMusic,
                    GameMusicCue.Map => mapMusic,
                    GameMusicCue.Room => roomMusic,
                    GameMusicCue.Battle => battleMusic,
                    _ => null
                };
            }
            if (!clip)
            {
                if (!_defaultMusic)
                {
                    _defaultMusic = Resources.Load<AudioClip>("Audio/CanonInD");
                }
                clip = _defaultMusic;
            }

            _requestedMusic = clip;
            if (!_music)
            {
                if (!clip)
                    return;
                _music = CreateSource(loop: true);
            }
            if (!_music.isPlaying && clip)
                StartTrack(clip);
        }

        private void Update() => AdvanceMusicFade(Time.unscaledDeltaTime);

        private void AdvanceMusicFade(float elapsed)
        {
            if (!_music || !_music.isPlaying)
                return;

            bool changingTrack = _music.clip != _requestedMusic;
            float target = changingTrack ? 0f : 1f;
            if (_musicGain != target)
                SetMusicGain(Mathf.MoveTowards(_musicGain, target, elapsed / MusicFadeDuration));

            if (changingTrack && _musicGain == 0f)
                StartTrack(_requestedMusic);
        }

        private void StartTrack(AudioClip clip)
        {
            _music.Stop();
            _music.clip = clip;
            SetMusicGain(0f);
            if (clip)
                _music.Play();
        }

        private void SetMusicGain(float gain)
        {
            _musicGain = gain;
            _music.volume = musicVolume * gain;
        }

        public void PlaySound(GameSoundCue cue)
        {
            if (!isActiveAndEnabled || soundVolume <= 0f)
            {
                return;
            }

            var clip = cue switch
            {
                GameSoundCue.BattleIntro => battleIntroSound,
                GameSoundCue.QueueCard => queueCardSound,
                GameSoundCue.PickUpCard => pickUpCardSound,
                GameSoundCue.ResolveTurn => resolveTurnSound,
                GameSoundCue.ButtonClick => buttonClickSound,
                _ => null
            };
            if (!clip && !_defaultSounds.TryGetValue(cue, out clip))
            {
                clip = Resources.Load<AudioClip>($"Audio/Ui/{cue}");
                _defaultSounds.Add(cue, clip);
            }
            if (!clip)
            {
                return;
            }

            if (!_effects)
            {
                _effects = CreateSource(loop: false);
                _effects.volume = soundVolume;
            }
            _effects.PlayOneShot(clip);
        }

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private void OnDisable()
        {
            if (_music)
            {
                _music.Stop();
            }
            if (_effects)
            {
                _effects.Stop();
            }
        }
    }
}
