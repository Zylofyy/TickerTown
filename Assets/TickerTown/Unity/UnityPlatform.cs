using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace TickerTown.UnityShell
{
    /// <summary>Unity implementation of the game's platform services: files, audio and quitting.</summary>
    public sealed class UnityPlatform : IPlatform
    {
        readonly AudioSource sfxSource;
        readonly AudioSource musicSource;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        // music: a shuffled playlist of synthesized lo-fi tracks, each rendered on a worker thread just before it's needed
        readonly Jukebox jukebox = new Jukebox((ulong)DateTime.Now.Ticks);
        readonly Dictionary<int, Task<float[]>> renders = new Dictionary<int, Task<float[]>>();
        bool musicWanted;
        int pending = -1, playing = -1;

        public UnityPlatform(GameObject host)
        {
            sfxSource = host.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = 1f;
            musicSource = host.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = false;
            musicSource.volume = 0.8f;
        }

        static string PathFor(string key) => Path.Combine(Application.persistentDataPath, key + ".json");

        public string Load(string key)
        {
            try
            {
                string p = PathFor(key);
                return File.Exists(p) ? File.ReadAllText(p) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Ticker Town: could not read " + key + ": " + e.Message);
                return null;
            }
        }

        public void Save(string key, string data)
        {
            try
            {
                string p = PathFor(key);
                string tmp = p + ".tmp";
                File.WriteAllText(tmp, data);
                if (File.Exists(p)) File.Delete(p);
                File.Move(tmp, p);
            }
            catch (Exception e)
            {
                Debug.LogError("Ticker Town: could not save " + key + ": " + e.Message);
            }
        }

        public void Delete(string key)
        {
            try { string p = PathFor(key); if (File.Exists(p)) File.Delete(p); } catch { }
        }

        static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, Math.Max(1, samples.Length), 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlaySfx(Sfx s)
        {
            if (!clips.TryGetValue(s, out var clip))
            {
                clip = MakeClip(s.ToString(), Synth.Make(s));
                clips[s] = clip;
            }
            sfxSource.PlayOneShot(clip);
        }

        Task<float[]> Render(int i)
        {
            if (!renders.TryGetValue(i, out var t)) { t = Task.Run(() => Lofi.Make(i)); renders[i] = t; }
            return t;
        }

        public void SetMusic(bool on)
        {
            musicWanted = on;
            if (!on) { musicSource.Pause(); return; }
            if (musicSource.clip != null && pending < 0) { musicSource.UnPause(); if (!musicSource.isPlaying) musicSource.Play(); return; }
            if (pending < 0) { pending = jukebox.Next(); Render(pending); }
        }

        public void NextTrack()
        {
            if (!musicWanted) return;
            musicSource.Stop();
            pending = jukebox.Next();
            Render(pending);
        }

        public string NowPlaying => musicWanted && (playing >= 0 || pending >= 0) ? Lofi.Title(pending >= 0 ? pending : playing) : null;

        /// <summary>Called every frame: starts tracks once they're rendered and moves on when one ends.</summary>
        public void Tick()
        {
            if (!musicWanted) return;
            if (pending >= 0)
            {
                var task = Render(pending);
                if (!task.IsCompleted) return;
                renders.Remove(pending);
                if (task.IsFaulted) { Debug.LogWarning("Ticker Town: music render failed: " + task.Exception?.GetBaseException().Message); pending = -1; return; }
                var old = musicSource.clip;
                musicSource.clip = MakeClip("lofi_" + pending, task.Result);
                if (old != null) UnityEngine.Object.Destroy(old);
                musicSource.Play();
                playing = pending;
                pending = -1;
                Render(jukebox.Peek());                     // get the next one ready
                return;
            }
            if (musicSource.clip != null && !musicSource.isPlaying) { pending = jukebox.Next(); Render(pending); }
        }

        public byte[] LoadAsset(string name)
        {
            var ta = Resources.Load<TextAsset>("TTArt/" + name);
            return ta != null ? ta.bytes : null;
        }

        public void Quit()
        {
#if UNITY_EDITOR
            Debug.Log("Ticker Town: quit requested (ignored in the editor).");
#else
            Application.Quit();
#endif
        }
    }
}
