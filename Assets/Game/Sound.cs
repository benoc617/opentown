using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    public enum Sfx { Step, Cash, Coins, Door, Ding, Crash, Thump, Explosion, Splash, Cast, Bite, Click, Buzz, Whack, Zap, Splat, Reel, Landed, Lost }

    /// Sound effects, synthesised when first needed so the project carries no audio files.
    [AutoStaticsCleanup]
    public static partial class Sound
    {
        const int Rate = 22050, Voices = 24;
        // How far an ordinary sound carries. Loudness falls with the square of the way there, so it is mostly gone by half.
        const float Range = 28;

        /// Whoever is listening; a sound too far from them is not played at all.
        public static Transform Ear;
        /// The most recent sounds asked for, heard or not. Tests read this.
        public static readonly List<Sfx> Heard = new();

        /// Raised for every sound that others in the same game should hear too.
        public static event Action<Sfx, Vector3, float, float> Shared;

        static readonly Dictionary<Sfx, AudioClip> clips = new();
        static readonly List<AudioSource> voices = new();
        static AudioClip engine, rotor;
        static AnimationCurve fade;
        static Transform root;

        /// Plays a sound at a place in the world. Reach is how far it carries.
        public static void Play(Sfx sound, Vector3 at, float volume = 1, float reach = Range, bool share = true)
        {
            Note(sound);
            if (share) Shared?.Invoke(sound, at, volume, reach);
            if (Ear == null || Vector3.Distance(Ear.position, at) > reach) return;
            var voice = Voice();
            voice.transform.position = at;
            (voice.spatialBlend, voice.maxDistance, voice.pitch) = (1, reach, UnityEngine.Random.Range(0.94f, 1.06f));
            voice.PlayOneShot(Clip(sound), Mathf.Clamp01(volume));
        }

        /// Plays a sound for the interface, with no place in the world.
        public static void Play(Sfx sound)
        {
            Note(sound);
            var voice = Voice();
            (voice.spatialBlend, voice.pitch) = (0, 1);
            voice.PlayOneShot(Clip(sound), 0.6f);
        }

        /// A looping engine or rotor note on a vehicle; its pitch is set by whoever asked for it.
        public static AudioSource Loop(Transform on, bool flies)
        {
            engine ??= Make("Engine", 1, Engine());
            rotor ??= Make("Rotor", 1, Rotor());
            var source = on.gameObject.AddComponent<AudioSource>();
            (source.clip, source.loop, source.playOnAwake, source.volume) = (flies ? rotor : engine, true, false, flies ? 0.5f : 0.3f);
            Shape(source, flies ? 50 : 22);
            return source;
        }

        static void Note(Sfx sound)
        {
            if (Heard.Count >= 64) Heard.RemoveAt(0);
            Heard.Add(sound);
        }

        static void Shape(AudioSource source, float reach)
        {
            (source.spatialBlend, source.rolloffMode, source.maxDistance, source.dopplerLevel) = (1, AudioRolloffMode.Custom, reach, 0);
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, fade ??= Fade());
        }

        /// Full volume close by, a quarter at half the reach, silent at the end of it.
        static AnimationCurve Fade()
        {
            var curve = new AnimationCurve();
            for (var step = 0; step <= 8; step++) curve.AddKey(step / 8f, Mathf.Pow(1 - step / 8f, 2));
            return curve;
        }

        /// A source that isn't busy, or the next in turn once all of them exist.
        static AudioSource Voice()
        {
            if (root == null)
            {
                root = new GameObject("Sound").transform;
                voices.Clear();
            }
            var free = voices.Find(voice => !voice.isPlaying);
            if (free == null && voices.Count < Voices)
            {
                free = new GameObject("Voice").AddComponent<AudioSource>();
                free.transform.SetParent(root, false);
                free.playOnAwake = false;
                Shape(free, Range);
                voices.Add(free);
            }
            return free ?? voices[UnityEngine.Random.Range(0, voices.Count)];
        }

        static AudioClip Clip(Sfx sound) => clips.TryGetValue(sound, out var clip) && clip != null ? clip : clips[sound] = Compose(sound);

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            // A world server has no sound device, and filling a clip there only logs a failure.
            if (Props.Unseen) return AudioClip.Create(name, 1, 1, Rate, false);
            var samples = new float[(int)(Rate * seconds)];
            for (var i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        const float Turn = Mathf.PI * 2;

        /// Random noise, smoothed more as the number gets smaller, which makes it duller.
        static Func<float> Noise(float sharpness)
        {
            var dice = new System.Random(7);
            var value = 0f;
            return () => value = Mathf.Lerp(value, (float)(dice.NextDouble() * 2 - 1), sharpness);
        }

        static float Ping(float t, float start, float pitch, float fade) => t < start ? 0 : Mathf.Sin(Turn * pitch * (t - start)) * Mathf.Exp(-(t - start) * fade);

        static AudioClip Compose(Sfx sound)
        {
            var hiss = Noise(sound is Sfx.Splash or Sfx.Crash ? 0.6f : sound == Sfx.Step ? 0.04f : 0.15f);
            return sound switch
            {
                // A soft thud: a low note that dies fast under a little dull scuff. Bright noise alone is a snare drum.
                Sfx.Step => Make("Step", 0.12f, t => (Ping(t, 0, 150, 34) * 0.8f + hiss() * 3 * Mathf.Exp(-t * 50)) * (1 - Mathf.Exp(-t * 500))),
                Sfx.Cash => Make("Cash", 0.4f, t => 0.5f * (Ping(t, 0, 1318, 12) + Ping(t, 0.09f, 1760, 10))),
                Sfx.Coins => Make("Coins", 0.45f, t => 0.4f * (Ping(t, 0, 880, 14) + Ping(t, 0.08f, 1175, 14) + Ping(t, 0.16f, 1568, 10))),
                Sfx.Door => Make("Door", 0.4f, t => hiss() * 1.4f * Mathf.Sin(Mathf.PI * t / 0.4f)),
                Sfx.Ding => Make("Ding", 0.9f, t => 0.45f * (Ping(t, 0, 988, 4) + 0.5f * Ping(t, 0, 1976, 6))),
                Sfx.Crash => Make("Crash", 0.5f, t => hiss() * 0.9f * Mathf.Exp(-t * 9) + Ping(t, 0, 70, 14) * 0.8f),
                Sfx.Thump => Make("Thump", 0.2f, t => Ping(t, 0, 90, 22) * 0.9f + hiss() * Mathf.Exp(-t * 40)),
                Sfx.Explosion => Make("Explosion", 1.6f, t => hiss() * 3 * Mathf.Exp(-t * 2.6f) + Ping(t, 0, 45, 4) * 0.7f),
                Sfx.Splash => Make("Splash", 0.6f, t => hiss() * 0.7f * Mathf.Exp(-t * 6) * (1 - Mathf.Exp(-t * 80))),
                Sfx.Cast => Make("Cast", 0.3f, t => hiss() * 1.2f * Mathf.Pow(Mathf.Sin(Mathf.PI * t / 0.3f), 2)),
                Sfx.Bite => Make("Bite", 0.3f, t => t % 0.14f < 0.08f ? Mathf.Sin(Turn * 1500 * t) * 0.4f : 0),
                Sfx.Buzz => Make("Buzz", 0.35f, t => Mathf.Sign(Mathf.Sin(Turn * 140 * t)) * 0.3f * Mathf.Sin(Mathf.PI * t / 0.35f)),
                Sfx.Whack => Make("Whack", 0.18f, t => Ping(t, 0, 240, 26) * 0.8f + hiss() * 1.5f * Mathf.Exp(-t * 45)),
                Sfx.Zap => Make("Zap", 0.35f, t => Mathf.Sin(Turn * (1900 - 2400 * t) * t) * 0.4f * Mathf.Exp(-t * 6)),
                Sfx.Reel => Make("Reel", 0.05f, t => Ping(t, 0, 2300, 140) * 0.3f + Ping(t, 0.022f, 1900, 160) * 0.2f),
                Sfx.Landed => Make("Landed", 0.6f, t => 0.4f * (Ping(t, 0, 784, 10) + Ping(t, 0.1f, 988, 10) + Ping(t, 0.2f, 1318, 7))),
                Sfx.Lost => Make("Lost", 0.5f, t => 0.4f * (Ping(t, 0, 392, 9) + Ping(t, 0.16f, 262, 8))),
                Sfx.Splat => Make("Splat", 0.3f, t => hiss() * 2.4f * Mathf.Exp(-t * 14)),
                _ => Make("Click", 0.04f, t => Ping(t, 0, 1200, 90) * 0.4f),
            };
        }

        /// A rough low note with whole numbers of cycles in its second, so it loops without a click.
        static Func<float, float> Engine()
        {
            var hiss = Noise(0.3f);
            float Saw(float t, float pitch) => t * pitch % 1 * 2 - 1;
            return t => Saw(t, 55) * 0.5f + Saw(t, 110) * 0.22f + Mathf.Sin(Turn * 27 * t) * 0.2f + hiss() * 0.08f;
        }

        /// Chopped air: noise that swells eleven times a second over a low hum.
        static Func<float, float> Rotor()
        {
            var hiss = Noise(0.12f);
            return t => hiss() * 2.4f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Turn * 11 * t), 3) + Mathf.Sin(Turn * 44 * t) * 0.15f;
        }
    }
}
