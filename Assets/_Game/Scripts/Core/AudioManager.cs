using UnityEngine;

namespace RideADino
{
    public enum SfxId { Jump, Land, TameSuccess, Fail, Buy, Upgrade, Click, Confirm, Deposit, Impact, Train, HuntStart, SecretAlert }

    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        AudioSource music, sfx, loop;
        AudioClip currentMusic;

        void Awake()
        {
            I = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = 0.45f; music.playOnAwake = false;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            loop = gameObject.AddComponent<AudioSource>();
            loop.loop = true; loop.volume = 0.35f; loop.playOnAwake = false;
        }

        AudioLibrarySO Lib => GameManager.I ? GameManager.I.audioLibrary : null;
        bool MusicOn => GameManager.I == null || GameManager.I.Data.musicOn;
        bool SfxOn => GameManager.I == null || GameManager.I.Data.sfxOn;

        public void PlayMusic(AudioClip clip)
        {
            if (clip == currentMusic && music.isPlaying) return;
            currentMusic = clip;
            music.clip = clip;
            if (clip && MusicOn) music.Play(); else music.Stop();
        }

        public void RefreshSettings()
        {
            if (!MusicOn) music.Stop();
            else if (currentMusic && !music.isPlaying) { music.clip = currentMusic; music.Play(); }
            if (!SfxOn) loop.Stop();
        }

        public void PlayClip(AudioClip clip, float vol = 1f, float pitch = 1f)
        {
            if (!clip || !SfxOn) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, vol);
        }

        public void SetLoop(AudioClip clip)
        {
            if (!SfxOn || clip == null) { loop.Stop(); return; }
            if (loop.clip == clip && loop.isPlaying) return;
            loop.clip = clip;
            loop.Play();
        }

        public void StopLoop() => loop.Stop();

        public void Play(SfxId id)
        {
            var l = Lib;
            if (!l) return;
            switch (id)
            {
                case SfxId.Jump: PlayClip(l.jump, 0.8f); break;
                case SfxId.Land: PlayClip(l.jumpLand, 0.8f); break;
                case SfxId.TameSuccess: PlayClip(l.tameSuccess); break;
                case SfxId.Fail: PlayClip(l.fail, 0.7f); break;
                case SfxId.Buy: PlayClip(l.buy); break;
                case SfxId.Upgrade: PlayClip(l.upgrade); break;
                case SfxId.Click: PlayClip(l.click, 0.6f); break;
                case SfxId.Confirm: PlayClip(l.confirm, 0.7f); break;
                case SfxId.Deposit: PlayClip(l.deposit); break;
                case SfxId.Impact: PlayClip(l.impact); break;
                case SfxId.Train: PlayClip(l.train, 0.5f, Random.Range(0.95f, 1.1f)); break;
                case SfxId.HuntStart: PlayClip(l.huntStart, 0.8f); break;
                case SfxId.SecretAlert: PlayClip(l.secretAlert); break;
            }
        }
    }
}
