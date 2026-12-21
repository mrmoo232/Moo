using UnityEngine;

namespace VoidRaid
{
    /// <summary>
    /// Original one-shot tones generated in code. No imported arcade samples.
    /// </summary>
    public static class ToneSynth
    {
        static AudioClip _playerShot;
        static AudioClip _alienShot;
        static AudioClip _shatter;
        static AudioClip _crash;
        static AudioClip _hit;
        static AudioClip _ui;
        static AudioClip _wave;
        static AudioClip _over;
        static AudioClip _firework;
        static AudioSource[] _voices;
        static int _cursor;
        static float _crashWindow;
        static int _crashCount;

        public static void Ensure(Transform parent)
        {
            if (_voices != null)
                return;

            _playerShot = Tone(920f, 0.07f, 28f, false, 7);
            _alienShot = Tone(170f, 0.14f, 10f, false, 3);
            _shatter = Noise(0.22f, 6f, 11);
            _crash = Noise(0.09f, 18f, 13);
            _hit = Tone(110f, 0.28f, 6f, false, 2);
            _ui = Tone(660f, 0.05f, 22f, false, 5);
            _wave = Chord(new[] { 523f, 659f, 784f }, 0.18f);
            _over = Chord(new[] { 392f, 311f, 233f }, 0.22f);
            _firework = Chord(new[] { 523f, 659f, 784f, 1046f }, 0.09f);

            _voices = new AudioSource[6];
            for (int i = 0; i < _voices.Length; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(parent, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.85f;
                src.minDistance = 1.5f;
                src.maxDistance = 28f;
                src.rolloffMode = AudioRolloffMode.Linear;
                _voices[i] = src;
            }
        }

        public static void PlayerShot(Vector3 pos) => Play(_playerShot, pos, 0.55f);
        public static void AlienShot(Vector3 pos) => Play(_alienShot, pos, 0.4f);
        public static void Shatter(Vector3 pos) => Play(_shatter, pos, 0.7f);
        public static void Hit(Vector3 pos) => Play(_hit, pos, 0.8f);
        public static void Ui() => Play(_ui, Vector3.zero, 0.35f, false);
        public static void Wave() => Play(_wave, Vector3.zero, 0.55f, false);
        public static void GameOver() => Play(_over, Vector3.zero, 0.6f, false);
        public static void Firework(Vector3 pos) => Play(_firework, pos, 0.65f);

        public static void Crash(Vector3 pos)
        {
            if (Time.time > _crashWindow)
            {
                _crashWindow = Time.time + 0.12f;
                _crashCount = 0;
            }
            if (_crashCount >= 3)
                return;
            _crashCount++;
            Play(_crash, pos, 0.45f);
        }

        static void Play(AudioClip clip, Vector3 pos, float volume, bool spatial = true)
        {
            if (_voices == null || clip == null)
                return;
            var src = _voices[_cursor];
            _cursor = (_cursor + 1) % _voices.Length;
            src.transform.position = pos;
            src.spatialBlend = spatial ? 0.85f : 0f;
            src.PlayOneShot(clip, volume);
        }

        static AudioClip Tone(float freq, float dur, float decay, bool noise, int seed)
        {
            return Build(dur, seed, (t, rng) =>
            {
                float env = Mathf.Exp(-decay * t);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t);
                return s * env;
            });
        }

        static AudioClip Noise(float dur, float decay, int seed)
        {
            return Build(dur, seed, (t, rng) =>
            {
                float env = Mathf.Exp(-decay * t);
                float s = (float)rng.NextDouble() * 2f - 1f;
                return s * env;
            });
        }

        static AudioClip Chord(float[] freqs, float dur)
        {
            return Build(dur * freqs.Length, 21, (t, rng) =>
            {
                int i = Mathf.Clamp((int)(t / dur), 0, freqs.Length - 1);
                float local = t - i * dur;
                float env = Mathf.Exp(-12f * local);
                return Mathf.Sin(2f * Mathf.PI * freqs[i] * local) * env;
            });
        }

        static AudioClip Build(float dur, int seed, System.Func<float, System.Random, float> sample)
        {
            const int rate = 44100;
            int count = Mathf.Max(1, (int)(rate * dur));
            var data = new float[count];
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Clamp(sample(t, rng) * 0.45f, -1f, 1f);
            }
            var clip = AudioClip.Create("void-raid-tone", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
