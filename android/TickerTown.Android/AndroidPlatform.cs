using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Android.Content;
using Android.Media;
using Android.Util;

namespace TickerTown.Droid
{
    /// <summary>Android implementation of the game's platform services: files, audio and quitting.</summary>
    public sealed class AndroidPlatform : Java.Lang.Object, IPlatform, SoundPool.IOnLoadCompleteListener, MediaPlayer.IOnCompletionListener
    {
        const string Tag = "TickerTown";
        readonly Android.App.Activity activity;
        readonly string saveDir, cacheDir;
        readonly SoundPool pool;
        readonly Dictionary<Sfx, int> soundIds = new Dictionary<Sfx, int>();
        readonly HashSet<int> loaded = new HashSet<int>();
        // music: a shuffled playlist of synthesized lo-fi tracks, rendered to WAV files in the cache on a worker thread
        readonly Jukebox jukebox = new Jukebox((ulong)DateTime.Now.Ticks);
        readonly Dictionary<int, Task> renders = new Dictionary<int, Task>();
        MediaPlayer music;
        bool musicWanted, musicPaused;
        int playing = -1, loading = -1, playToken;

        public AndroidPlatform(Android.App.Activity activity)
        {
            this.activity = activity;
            saveDir = activity.FilesDir.AbsolutePath;
            cacheDir = activity.CacheDir.AbsolutePath;
            var attrs = new AudioAttributes.Builder().SetUsage(AudioUsageKind.Game).SetContentType(AudioContentType.Sonification).Build();
            pool = new SoundPool.Builder().SetMaxStreams(6).SetAudioAttributes(attrs).Build();
            pool.SetOnLoadCompleteListener(this);
            // Synthesize every sound effect up front so the first tap isn't silent.
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
            {
                try
                {
                    string path = Path.Combine(cacheDir, "sfx_" + s + ".wav");
                    WriteWav(path, Synth.Make(s));
                    soundIds[s] = pool.Load(path, 1);
                }
                catch (Exception e) { Log.Warn(Tag, "sfx " + s + ": " + e.Message); }
            }
            try { File.Delete(Path.Combine(cacheDir, "music.wav")); } catch { }   // the old chiptune loop
        }

        // ------------------------------------------------------------------ saves

        string PathFor(string key) => Path.Combine(saveDir, key + ".json");

        public string Load(string key)
        {
            try
            {
                string p = PathFor(key);
                return File.Exists(p) ? File.ReadAllText(p) : null;
            }
            catch (Exception e)
            {
                Log.Warn(Tag, "could not read " + key + ": " + e.Message);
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
                Log.Error(Tag, "could not save " + key + ": " + e.Message);
            }
        }

        public void Delete(string key)
        {
            try { string p = PathFor(key); if (File.Exists(p)) File.Delete(p); } catch { }
        }

        // ------------------------------------------------------------------ audio

        public void OnLoadComplete(SoundPool soundPool, int sampleId, int status)
        {
            if (status == 0) lock (loaded) loaded.Add(sampleId);
        }

        public void PlaySfx(Sfx s)
        {
            if (!soundIds.TryGetValue(s, out int id)) return;
            lock (loaded) if (!loaded.Contains(id)) return;
            pool.Play(id, 1f, 1f, 1, 0, 1f);
        }

        string TrackPath(int i) => Path.Combine(cacheDir, "lofi_" + i + ".wav");

        /// <summary>Renders a track to the cache unless it's already there (or on its way).</summary>
        Task Render(int i)
        {
            lock (renders)
            {
                if (renders.TryGetValue(i, out var t)) return t;
                string path = TrackPath(i);
                t = File.Exists(path) ? Task.CompletedTask : Task.Run(() =>
                {
                    string tmp = path + ".tmp";
                    WriteWav(tmp, Lofi.Make(i));
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                });
                renders[i] = t;
                return t;
            }
        }

        /// <summary>Plays track `i` as soon as it's rendered (a newer request cancels an older one).</summary>
        void Play(int i)
        {
            int token = ++playToken;
            loading = i;
            Render(i).ContinueWith(t => activity.RunOnUiThread(() =>
            {
                if (token != playToken || !musicWanted) return;
                loading = -1;
                if (t.IsFaulted) { Log.Warn(Tag, "music render failed: " + t.Exception?.GetBaseException().Message); return; }
                StartPlayer(i);
            }));
        }

        void StartPlayer(int i)
        {
            try
            {
                if (music != null) { try { music.Release(); } catch { } music = null; }
                music = new MediaPlayer();
                music.SetAudioAttributes(new AudioAttributes.Builder().SetUsage(AudioUsageKind.Game).SetContentType(AudioContentType.Music).Build());
                music.SetDataSource(TrackPath(i));
                music.Looping = false;
                music.SetVolume(0.7f, 0.7f);
                music.SetOnCompletionListener(this);
                music.Prepare();
                if (!musicPaused) music.Start();
                playing = i;
            }
            catch (Exception e)
            {
                Log.Warn(Tag, "music: " + e.Message);
                music = null;
                return;
            }
            // get the next track ready, and only keep the current and next ones on disk
            int next = jukebox.Peek();
            Render(next);
            try
            {
                foreach (var f in Directory.GetFiles(cacheDir, "lofi_*.wav"))
                    if (f != TrackPath(i) && f != TrackPath(next)) { File.Delete(f); lock (renders) renders.Remove(int.Parse(Path.GetFileNameWithoutExtension(f).Substring(5))); }
            }
            catch (Exception e) { Log.Warn(Tag, "music cache: " + e.Message); }
        }

        public void OnCompletion(MediaPlayer mp)
        {
            if (musicWanted) Play(jukebox.Next());
        }

        public void SetMusic(bool on)
        {
            musicWanted = on;
            if (!on) { if (music != null && music.IsPlaying) music.Pause(); return; }
            if (music != null) { if (!musicPaused && !music.IsPlaying) music.Start(); return; }
            if (loading < 0) Play(jukebox.Next());
        }

        public void NextTrack()
        {
            if (!musicWanted) return;
            if (music != null) { try { music.Stop(); } catch { } }
            Play(jukebox.Next());
        }

        public string NowPlaying => musicWanted ? (loading >= 0 ? Lofi.Title(loading) : playing >= 0 ? Lofi.Title(playing) : null) : null;

        /// <summary>Called by the activity when the app goes to the background or returns.</summary>
        public void OnPause()
        {
            musicPaused = true;
            if (music != null && music.IsPlaying) music.Pause();
            pool.AutoPause();
        }

        public void OnResume()
        {
            musicPaused = false;
            pool.AutoResume();
            if (musicWanted) SetMusic(true);
        }

        public void Release()
        {
            try { music?.Release(); } catch { }
            music = null;
            pool.Release();
        }

        public byte[] LoadAsset(string name)
        {
            try
            {
                using (var s = activity.Assets.Open("TTArt/" + name + ".bytes"))
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
            catch (Exception) { return null; }
        }

        public void Quit()
        {
            activity.FinishAffinity();
        }

        /// <summary>Writes mono float samples as a 16-bit PCM WAV file.</summary>
        static void WriteWav(string path, float[] samples)
        {
            int n = Math.Max(1, samples.Length);
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                w.Write(36 + n * 2);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16);
                w.Write((short)1);           // PCM
                w.Write((short)1);           // mono
                w.Write(Synth.Rate);
                w.Write(Synth.Rate * 2);     // byte rate
                w.Write((short)2);           // block align
                w.Write((short)16);          // bits per sample
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                w.Write(n * 2);
                for (int i = 0; i < n; i++)
                {
                    float v = i < samples.Length ? samples[i] : 0f;
                    v = Math.Max(-1f, Math.Min(1f, v));
                    w.Write((short)(v * 32767));
                }
            }
        }
    }
}
