using System.Collections.Generic;
using UnityEngine;

namespace VoidRaid
{
    /// <summary>
    /// Block-built craft. Cinders are the ordinary hulls. Prisms are the minority:
    /// a crystal spire that cycles hue, scores higher, and bursts into a firework.
    /// </summary>
    public sealed class VoxelAlien : MonoBehaviour
    {
        public int Column;
        public int Row;
        public bool Prism;
        public bool Alive = true;
        public int Score => Prism ? 500 : 100;

        Material _prismMat;
        readonly List<Renderer> _glow = new List<Renderer>();
        float _hueOffset;

        static readonly Vector3Int[] CinderBlocks =
        {
            new Vector3Int(0, 0, 0),
            new Vector3Int(0, 0, 1),
            new Vector3Int(0, 0, 2),
            new Vector3Int(0, 0, 3),
            new Vector3Int(0, 1, 1),
            new Vector3Int(-2, 0, 1),
            new Vector3Int(-1, 0, 1),
            new Vector3Int(1, 0, 1),
            new Vector3Int(2, 0, 1),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 0, 0),
            new Vector3Int(0, -1, 1)
        };

        static readonly Vector3Int[] PrismBlocks =
        {
            new Vector3Int(0, 0, 0),
            new Vector3Int(0, 0, 1),
            new Vector3Int(0, 0, 2),
            new Vector3Int(-1, 0, 1),
            new Vector3Int(1, 0, 1),
            new Vector3Int(0, 1, 1),
            new Vector3Int(0, 2, 1),
            new Vector3Int(0, 3, 1),
            new Vector3Int(0, 1, 2),
            new Vector3Int(0, 2, 0)
        };

        public static VoxelAlien Spawn(Transform parent, int column, int row, bool prism, float hueOffset)
        {
            VoidRaidMaterials.Ensure();
            var go = new GameObject(prism ? "Prism" : "Cinder");
            go.transform.SetParent(parent, false);
            go.layer = GameLayers.Alien;
            var alien = go.AddComponent<VoxelAlien>();
            alien.Column = column;
            alien.Row = row;
            alien.Prism = prism;
            alien._hueOffset = hueOffset;
            alien.Build(prism ? PrismBlocks : CinderBlocks);
            return alien;
        }

        void Build(Vector3Int[] cells)
        {
            const float size = 0.16f;
            if (Prism)
                _prismMat = VoidRaidMaterials.MakePrism();

            for (int i = 0; i < cells.Length; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Block";
                cube.transform.SetParent(transform, false);
                cube.transform.localPosition = (Vector3)cells[i] * size;
                cube.transform.localScale = Vector3.one * size * 0.92f;
                cube.layer = GameLayers.Alien;
                var col = cube.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                    Destroy(col);
                }
                var renderer = cube.GetComponent<Renderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                bool glow = Prism && cells[i].y >= 1;
                if (glow)
                {
                    renderer.sharedMaterial = _prismMat;
                    _glow.Add(renderer);
                }
                else if (cells[i].y > 0 || cells[i].z >= 3)
                    renderer.sharedMaterial = VoidRaidMaterials.Accent;
                else
                    renderer.sharedMaterial = VoidRaidMaterials.Hull;
            }

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Prism ? new Vector3(0f, 0.18f, 0.16f) : new Vector3(0f, 0.02f, 0.22f);
            box.size = Prism ? new Vector3(0.55f, 0.7f, 0.55f) : new Vector3(0.85f, 0.42f, 0.72f);
            TickHue();
        }

        public void TickHue()
        {
            if (!Prism || _prismMat == null)
                return;
            float h = Mathf.Repeat(Time.time * 0.22f + _hueOffset, 1f);
            VoidRaidMaterials.Paint(_prismMat, Color.HSVToRGB(h, 0.78f, 1f));
        }

        public void DestroyCraft(bool shot)
        {
            if (!Alive)
                return;
            Alive = false;
            var box = GetComponent<Collider>();
            if (box != null)
                box.enabled = false;

            if (Prism && shot)
            {
                FireworkBurst.Play(transform.position);
                ToneSynth.Firework(transform.position);
                Destroy(gameObject);
                return;
            }

            if (shot)
            {
                Shatter();
                ToneSynth.Shatter(transform.position);
            }
            Destroy(gameObject);
        }

        void Shatter()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var source = renderers[i];
                if (!DebrisCap.TryTake())
                    break;
                var chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "Cinder Chunk";
                chunk.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                chunk.transform.localScale = source.transform.lossyScale;
                chunk.layer = GameLayers.Debris;
                var renderer = chunk.GetComponent<Renderer>();
                renderer.sharedMaterial = source.sharedMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var body = chunk.AddComponent<Rigidbody>();
                body.mass = 0.18f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                Vector3 kick = (source.transform.position - transform.position) + Random.insideUnitSphere * 0.45f;
                kick.y += 0.8f;
                body.linearVelocity = kick * 3.2f;
                body.angularVelocity = Random.insideUnitSphere * 4f;
                chunk.AddComponent<DebrisChunk>();
            }
        }

        void OnDestroy()
        {
            if (_prismMat != null)
                Destroy(_prismMat);
        }
    }

    public static class DebrisCap
    {
        public const int MaxLive = 48;
        static readonly List<DebrisChunk> Live = new List<DebrisChunk>();

        public static bool TryTake()
        {
            while (Live.Count >= MaxLive)
            {
                var old = Live[0];
                Live.RemoveAt(0);
                if (old != null)
                    Object.Destroy(old.gameObject);
            }
            return true;
        }

        public static void Register(DebrisChunk chunk)
        {
            Live.Add(chunk);
        }

        public static void Unregister(DebrisChunk chunk)
        {
            Live.Remove(chunk);
        }
    }

    public sealed class DebrisChunk : MonoBehaviour
    {
        float _dieAt;
        bool _crashed;

        void OnEnable()
        {
            _dieAt = Time.time + 3.6f;
            DebrisCap.Register(this);
        }

        void Update()
        {
            if (Time.time >= _dieAt)
                Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (_crashed)
                return;
            if (collision.relativeVelocity.magnitude < 1.2f)
                return;
            _crashed = true;
            ToneSynth.Crash(transform.position);
        }

        void OnDestroy()
        {
            DebrisCap.Unregister(this);
        }
    }

    public static class FireworkBurst
    {
        const int MaxLive = 3;
        static readonly List<GameObject> Live = new List<GameObject>();

        public static void Play(Vector3 position)
        {
            VoidRaidMaterials.Ensure();
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (Live[i] == null)
                    Live.RemoveAt(i);
            }
            while (Live.Count >= MaxLive)
            {
                var old = Live[0];
                Live.RemoveAt(0);
                if (old != null)
                    Object.Destroy(old);
            }

            var go = new GameObject("Prism Firework");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.9f;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.25f, 0.4f), 0f),
                    new GradientColorKey(new Color(1f, 0.86f, 0.25f), 0.25f),
                    new GradientColorKey(new Color(0.35f, 1f, 0.55f), 0.5f),
                    new GradientColorKey(new Color(0.3f, 0.65f, 1f), 0.75f),
                    new GradientColorKey(new Color(0.85f, 0.35f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 0.6f),
                    new GradientAlphaKey(0f, 1f)
                });
            var start = new ParticleSystem.MinMaxGradient(gradient);
            start.mode = ParticleSystemGradientMode.RandomColor;
            main.startColor = start;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = VoidRaidMaterials.Firework;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play();
            Live.Add(go);
            Object.Destroy(go, 2.1f);
        }
    }
}
