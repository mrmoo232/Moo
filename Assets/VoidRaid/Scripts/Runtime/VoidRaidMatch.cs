using System.Collections.Generic;
using UnityEngine;

namespace VoidRaid
{
    /// <summary>
    /// The only cabinet in this slice. Mounted by CabinetHost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoidRaidMatch : MonoBehaviour, IArcadeCabinet
    {
        public const string Id = "void-raid";
        public string CabinetId => Id;
        public string DisplayName => "Void Raid";

        public static VoidRaidMatch Instance { get; private set; }

        enum Phase
        {
            Choose,
            Play,
            WaveClear,
            GameOver
        }

        PlayerRig _rig;
        Transform _alienRoot;
        Transform _bulkRoot;
        readonly List<VoxelAlien> _aliens = new List<VoxelAlien>();
        ModePlate _skyPlate;
        ModePlate _horizonPlate;
        TextMesh _hud;
        TextMesh _title;
        Transform _flash;
        Phase _phase = Phase.Choose;
        AimMode _mode = AimMode.Horizon;
        int _score;
        int _lives = 3;
        int _wave = 1;
        float _march;
        float _marchDir = 1f;
        float _advance;
        float _fireTimer = 1.2f;
        float _rightCd;
        float _leftCd;
        float _invuln;
        float _phaseTimer;
        float _blend;
        float _flashTimer;
        string _message = "Choose an aim mode.";

        void Awake()
        {
            Instance = this;
            VoidRaidMaterials.Ensure();
            BuildArena();
            _rig = gameObject.AddComponent<PlayerRig>();
            _rig.Build();
            _flash = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _flash.name = "Hit Flash";
            _flash.SetParent(_rig.Head, false);
            _flash.localPosition = new Vector3(0f, 0f, 0.18f);
            _flash.localScale = new Vector3(0.22f, 0.14f, 0.004f);
            var flashCol = _flash.GetComponent<Collider>();
            if (flashCol != null)
                Destroy(flashCol);
            var flashRenderer = _flash.GetComponent<Renderer>();
            flashRenderer.sharedMaterial = VoidRaidMaterials.BoltAlien;
            flashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flash.gameObject.SetActive(false);

            var others = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < others.Length; i++)
            {
                if (others[i] != null && others[i].transform != _rig.Head)
                    Destroy(others[i].gameObject);
            }

            if (ArcadeSession.AimChosen)
                _mode = ArcadeSession.AimMode;
            ShowPlates(true);
            ToneSynth.Ui();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Mount(Transform root) { }
        public void Dismount() { }

        void Update()
        {
            if (_rig == null)
                return;

            for (int i = 0; i < _aliens.Count; i++)
            {
                if (_aliens[i] != null)
                    _aliens[i].TickHue();
            }

            FaceText(_hud, _rig.Head.position);
            FaceText(_title, _rig.Head.position);
            if (_skyPlate != null)
                _skyPlate.Face(_rig.Head.position);
            if (_horizonPlate != null)
                _horizonPlate.Face(_rig.Head.position);

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _flash != null)
                    _flash.gameObject.SetActive(false);
            }

            switch (_phase)
            {
                case Phase.Choose:
                    TickChoose();
                    break;
                case Phase.Play:
                    TickPlay();
                    break;
                case Phase.WaveClear:
                    TickWaveClear();
                    break;
                case Phase.GameOver:
                    TickGameOver();
                    break;
            }

            WriteHud();
        }

        void TickChoose()
        {
            _message = "Look at a plate and pull the trigger.\n1 Skyward    2 Horizon";
            AimMode aimed = _mode;
            bool hovering = false;
            if (PlateHit(_rig.Primary, out var modeA))
            {
                aimed = modeA;
                hovering = true;
            }
            else if (PlateHit(_rig.Secondary, out var modeB))
            {
                aimed = modeB;
                hovering = true;
            }
            _skyPlate.SetHot(aimed == AimMode.Skyward);
            _horizonPlate.SetHot(aimed == AimMode.Horizon);

            if (_rig.SkyEdge)
                Begin(AimMode.Skyward);
            else if (_rig.HorizonEdge)
                Begin(AimMode.Horizon);
            else if (_rig.ToggleEdge)
                Highlight(aimed == AimMode.Skyward ? AimMode.Horizon : AimMode.Skyward);
            else if (hovering && (_rig.Primary.FireEdge || _rig.Secondary.FireEdge))
                Begin(aimed);
            else if (_rig.ConfirmEdge)
                Begin(aimed);
        }

        void Highlight(AimMode mode)
        {
            _mode = mode;
            _skyPlate.SetHot(mode == AimMode.Skyward);
            _horizonPlate.SetHot(mode == AimMode.Horizon);
            ToneSynth.Ui();
        }

        void Begin(AimMode mode)
        {
            ApplyMode(mode, snapPitch: true);
            ArcadeSession.SetAimMode(mode);
            _score = 0;
            _lives = 3;
            _wave = 1;
            _phase = Phase.Play;
            ShowPlates(false);
            SpawnWave(snap: true);
            _message = "Defend the line.";
            ToneSynth.Ui();
        }

        void TickPlay()
        {
            ReadModeSwitch();
            _rightCd -= Time.deltaTime;
            _leftCd -= Time.deltaTime;
            TryPlayerFire(_rig.Primary, ref _rightCd);
            TryPlayerFire(_rig.Secondary, ref _leftCd);
            March();
            PlaceAliens();
            if (_blend > 0f)
            {
                _blend -= Time.deltaTime;
            }
            else
            {
                AlienFire();
                if (BreachIfNeeded())
                    return;
            }
            if (CountAlive() == 0)
                EnterWaveClear();
        }

        void TickWaveClear()
        {
            _phaseTimer -= Time.deltaTime;
            _message = "WAVE CLEAR";
            if (_phaseTimer > 0f)
                return;
            _wave++;
            _phase = Phase.Play;
            SpawnWave(snap: true);
            _message = "Wave " + _wave;
        }

        void TickGameOver()
        {
            _message = "GAME OVER\nTrigger or R restarts.  1 / 2 changes aim.";
            ReadModeSwitch();
            if (_phaseTimer > 0f)
            {
                _phaseTimer -= Time.deltaTime;
                return;
            }
            if (_rig.Primary.FireEdge || _rig.Secondary.FireEdge || _rig.RestartEdge || _rig.ConfirmEdge)
            {
                _score = 0;
                _lives = 3;
                _wave = 1;
                _phase = Phase.Play;
                ShowPlates(false);
                SpawnWave(snap: true);
                _message = "Defend the line.";
                ToneSynth.Ui();
            }
        }

        void ReadModeSwitch()
        {
            if (_rig.SkyEdge)
                ApplyMode(AimMode.Skyward, snapPitch: true);
            else if (_rig.HorizonEdge)
                ApplyMode(AimMode.Horizon, snapPitch: true);
            else if (_rig.ToggleEdge)
                ApplyMode(_mode == AimMode.Skyward ? AimMode.Horizon : AimMode.Skyward, snapPitch: true);
        }

        void ApplyMode(AimMode mode, bool snapPitch)
        {
            if (_mode != mode)
                _blend = 0.45f;
            _mode = mode;
            ArcadeSession.SetAimMode(mode);
            if (snapPitch)
                _rig.NudgeDesktopPitch(mode);
        }

        void TryPlayerFire(HandAim hand, ref float cooldown)
        {
            if (!hand.Tracked || !hand.FireEdge || cooldown > 0f)
                return;
            if (hand.Forward.sqrMagnitude < 0.001f)
                return;
            Bolt.Spawn(hand.Origin, hand.Forward, BoltOwner.Player);
            ToneSynth.PlayerShot(hand.Origin);
            cooldown = 0.28f;
        }

        void March()
        {
            float alive = CountAlive();
            float total = PlayfieldLayout.Columns * PlayfieldLayout.Rows;
            float missing = 1f - (alive / total);
            float speed = 1.05f + (_wave - 1) * 0.22f + missing * 2.35f;
            _march += _marchDir * speed * Time.deltaTime;

            float minX = 999f;
            float maxX = -999f;
            bool any = false;
            for (int i = 0; i < _aliens.Count; i++)
            {
                var alien = _aliens[i];
                if (alien == null || !alien.Alive)
                    continue;
                any = true;
                float x = PlayfieldLayout.ColumnX(alien.Column, _march);
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
            }
            if (!any)
                return;

            if (maxX > PlayfieldLayout.MarchLimit)
            {
                _march -= maxX - PlayfieldLayout.MarchLimit;
                if (_marchDir > 0f)
                {
                    _marchDir = -1f;
                    _advance += PlayfieldLayout.AdvanceStep;
                }
            }
            else if (minX < -PlayfieldLayout.MarchLimit)
            {
                _march += -PlayfieldLayout.MarchLimit - minX;
                if (_marchDir < 0f)
                {
                    _marchDir = 1f;
                    _advance += PlayfieldLayout.AdvanceStep;
                }
            }
        }

        void PlaceAliens()
        {
            float step = 22f * Time.deltaTime;
            for (int i = 0; i < _aliens.Count; i++)
            {
                var alien = _aliens[i];
                if (alien == null || !alien.Alive)
                    continue;
                Vector3 target = PlayfieldLayout.Position(_mode, alien.Column, alien.Row, _march, _advance);
                target.y += Mathf.Sin(Time.time * 2.1f + alien.Column * 0.7f) * 0.04f;
                alien.transform.position = Vector3.MoveTowards(alien.transform.position, target, step);
                Vector3 look = PlayfieldLayout.DefensivePoint(alien.transform.position.x) - alien.transform.position;
                if (look.sqrMagnitude > 0.01f)
                    alien.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            }
        }

        void AlienFire()
        {
            _fireTimer -= Time.deltaTime;
            if (_fireTimer > 0f)
                return;
            _fireTimer = Mathf.Max(0.72f, 1.7f - (_wave - 1) * 0.11f);
            if (CountBolts(BoltOwner.Alien) >= 3)
                return;
            var shooter = RandomLiving();
            if (shooter == null)
                return;
            Vector3 target = PlayfieldLayout.DefensivePoint(shooter.transform.position.x + Random.Range(-0.18f, 0.18f));
            Vector3 dir = target - shooter.transform.position;
            if (dir.sqrMagnitude < 0.01f)
                return;
            Bolt.Spawn(shooter.transform.position + dir.normalized * 0.4f, dir, BoltOwner.Alien);
            ToneSynth.AlienShot(shooter.transform.position);
        }

        bool BreachIfNeeded()
        {
            bool breached = false;
            for (int i = _aliens.Count - 1; i >= 0; i--)
            {
                var alien = _aliens[i];
                if (alien == null || !alien.Alive)
                    continue;
                if (!PlayfieldLayout.ReachedLine(_mode, alien.transform.position))
                    continue;
                breached = true;
                alien.DestroyCraft(shot: false);
            }
            if (!breached)
                return false;

            _advance = Mathf.Max(0f, _advance - PlayfieldLayout.AdvanceStep);
            LoseLife("They crossed the line.");
            return _phase != Phase.Play;
        }

        public static void ReportAlienShot(VoxelAlien alien, Vector3 point)
        {
            if (Instance != null)
                Instance.OnAlienKilled(alien, point);
        }

        void OnAlienKilled(VoxelAlien alien, Vector3 point)
        {
            if (alien == null || !alien.Alive || _phase != Phase.Play)
                return;
            _score += alien.Score;
            Popup(point, alien.Prism ? "+500" : "+100", alien.Prism
                ? new Color(1f, 0.84f, 0.35f)
                : new Color(0.7f, 0.95f, 1f));
            alien.DestroyCraft(shot: true);
        }

        public bool TryHitPlayer(Vector3 from, Vector3 to)
        {
            if (_phase != Phase.Play || Time.time < _invuln || _rig == null || _rig.Head == null)
                return false;
            Vector3 head = _rig.Head.position;
            if (SegmentNear(from, to, head, 0.16f))
                return true;
            if (head.y < 1.15f)
                return false;
            Vector3 body = new Vector3(head.x, 0.95f, head.z);
            return SegmentNear(from, to, body, 0.4f);
        }

        public void PlayerStruck()
        {
            LoseLife("Hit.");
        }

        void LoseLife(string reason)
        {
            if (_phase != Phase.Play || Time.time < _invuln)
                return;
            _lives--;
            _invuln = Time.time + 1.25f;
            _flashTimer = 0.16f;
            if (_flash != null)
                _flash.gameObject.SetActive(true);
            ToneSynth.Hit(_rig.Head.position);
            if (_lives <= 0)
            {
                EnterGameOver();
                return;
            }
            _message = reason + "  " + _lives + " left.";
        }

        void EnterWaveClear()
        {
            _phase = Phase.WaveClear;
            _phaseTimer = 2.2f;
            ToneSynth.Wave();
        }

        void EnterGameOver()
        {
            _phase = Phase.GameOver;
            _phaseTimer = 0.45f;
            _message = "GAME OVER";
            ToneSynth.GameOver();
        }

        void SpawnWave(bool snap)
        {
            ClearCraft();
            if (_bulkRoot != null)
                Destroy(_bulkRoot.gameObject);
            _bulkRoot = Bulkheads.Build(transform);
            _march = 0f;
            _marchDir = 1f;
            _advance = 0f;
            _blend = 0.35f;
            _fireTimer = 1.3f;
            int shift = (_wave - 1) % PlayfieldLayout.Columns;
            for (int row = 0; row < PlayfieldLayout.Rows; row++)
            {
                for (int col = 0; col < PlayfieldLayout.Columns; col++)
                {
                    bool prism =
                        (col == (1 + shift) % PlayfieldLayout.Columns && row == 2) ||
                        (col == (3 + shift) % PlayfieldLayout.Columns && row == 0) ||
                        (col == (5 + shift) % PlayfieldLayout.Columns && row == 3) ||
                        (col == (6 + shift) % PlayfieldLayout.Columns && row == 1);
                    var alien = VoxelAlien.Spawn(_alienRoot, col, row, prism, col * 0.17f + row * 0.11f);
                    alien.transform.position = PlayfieldLayout.Position(_mode, col, row, _march, _advance);
                    _aliens.Add(alien);
                }
            }
            if (!snap)
                _blend = 0.45f;
        }

        void ClearCraft()
        {
            for (int i = _aliens.Count - 1; i >= 0; i--)
            {
                if (_aliens[i] != null)
                    Destroy(_aliens[i].gameObject);
            }
            _aliens.Clear();
            var bolts = FindObjectsByType<Bolt>(FindObjectsSortMode.None);
            for (int i = 0; i < bolts.Length; i++)
            {
                if (bolts[i] != null)
                    Destroy(bolts[i].gameObject);
            }
        }

        int CountAlive()
        {
            int n = 0;
            for (int i = 0; i < _aliens.Count; i++)
            {
                if (_aliens[i] != null && _aliens[i].Alive)
                    n++;
            }
            return n;
        }

        VoxelAlien RandomLiving()
        {
            int live = CountAlive();
            if (live == 0)
                return null;
            int pick = Random.Range(0, live);
            for (int i = 0; i < _aliens.Count; i++)
            {
                if (_aliens[i] == null || !_aliens[i].Alive)
                    continue;
                if (pick == 0)
                    return _aliens[i];
                pick--;
            }
            return null;
        }

        int CountBolts(BoltOwner owner)
        {
            var bolts = FindObjectsByType<Bolt>(FindObjectsSortMode.None);
            int n = 0;
            for (int i = 0; i < bolts.Length; i++)
            {
                if (bolts[i] != null && bolts[i].Owner == owner)
                    n++;
            }
            return n;
        }

        bool PlateHit(HandAim hand, out AimMode mode)
        {
            mode = _mode;
            if (!hand.Tracked)
                return false;
            if (!Physics.Raycast(hand.Origin, hand.Forward, out var hit, 12f, GameLayers.MenuMask, QueryTriggerInteraction.Ignore))
                return false;
            var plate = hit.collider.GetComponent<ModePlate>();
            if (plate == null)
                return false;
            mode = plate.Mode;
            return true;
        }

        void ShowPlates(bool show)
        {
            if (_skyPlate != null)
                _skyPlate.gameObject.SetActive(show);
            if (_horizonPlate != null)
                _horizonPlate.gameObject.SetActive(show);
        }

        void WriteHud()
        {
            if (_hud == null)
                return;
            string aim = _mode == AimMode.Skyward ? "SKYWARD" : "HORIZON";
            _hud.text =
                "VOID RAID\n" +
                "SCORE  " + _score + "\n" +
                "LIVES  " + _lives + "    WAVE  " + _wave + "\n" +
                "AIM  " + aim + "\n" +
                "CINDER 100    PRISM 500\n" +
                _message;
        }

        void BuildArena()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.055f, 0.07f);

            var lightGo = new GameObject("Key Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.85f;
            light.color = new Color(0.85f, 0.9f, 1f);
            light.shadows = LightShadows.None;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, -0.5f, 8f);
            floor.transform.localScale = new Vector3(28f, 1f, 28f);
            floor.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.Floor;
            floor.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "Defensive Line";
            line.transform.SetParent(transform, false);
            line.transform.position = new Vector3(0f, 0.03f, 1.55f);
            line.transform.localScale = new Vector3(8.2f, 0.04f, 0.08f);
            Strip(line);
            line.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.Line;

            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -7.2f : 7.2f;
                float z = i % 2 == 0 ? 2f : 12f;
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Post";
                post.transform.SetParent(transform, false);
                post.transform.position = new Vector3(x, 1.4f, z);
                post.transform.localScale = new Vector3(0.18f, 2.8f, 0.18f);
                Strip(post);
                post.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.Post;
            }

            _alienRoot = new GameObject("Aliens").transform;
            _alienRoot.SetParent(transform, false);

            _title = MakeText("Title", "VOID RAID", 0.07f, new Color(0.6f, 0.95f, 1f));
            _title.transform.position = new Vector3(0f, 4.1f, 13.2f);

            _hud = MakeText("Hud", "", 0.032f, new Color(0.78f, 0.94f, 1f));
            _hud.transform.position = new Vector3(-1.45f, 1.55f, 1.25f);
            _hud.anchor = TextAnchor.UpperCenter;

            _skyPlate = MakePlate("Skyward Plate", AimMode.Skyward, new Vector3(-1.2f, 1.35f, 2.95f),
                "SKYWARD\nLook up.\nThe raid is overhead.");
            _horizonPlate = MakePlate("Horizon Plate", AimMode.Horizon, new Vector3(1.2f, 1.35f, 2.95f),
                "HORIZON\nEye level.\nKeep your arms down.");
        }

        ModePlate MakePlate(string name, AimMode mode, Vector3 position, string label)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = name;
            board.transform.SetParent(transform, false);
            board.transform.position = position;
            board.transform.localScale = new Vector3(1.15f, 0.72f, 0.06f);
            board.layer = GameLayers.Ui;
            board.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.Panel;
            board.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var plate = board.AddComponent<ModePlate>();
            plate.Mode = mode;
            plate.Renderer = board.GetComponent<Renderer>();
            var text = MakeText(name + " Label", label, 0.028f, Color.white);
            text.transform.SetParent(board.transform, false);
            text.transform.localPosition = new Vector3(0f, 0f, 0.65f);
            text.transform.localRotation = Quaternion.identity;
            text.transform.localScale = new Vector3(1f / 1.15f, 1f / 0.72f, 1f);
            plate.Label = text.transform;
            return plate;
        }

        static TextMesh MakeText(string name, string text, float characterSize, Color color)
        {
            var go = new GameObject(name);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.characterSize = characterSize;
            mesh.fontSize = 56;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            mesh.font = BuiltinFont();
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return mesh;
        }

        static Font _font;
        static Font BuiltinFont()
        {
            if (_font != null)
                return _font;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _font;
        }

        static void FaceText(TextMesh mesh, Vector3 eye)
        {
            if (mesh == null)
                return;
            Vector3 dir = eye - mesh.transform.position;
            if (dir.sqrMagnitude < 0.001f)
                return;
            mesh.transform.rotation = Quaternion.LookRotation(dir);
        }

        static void Strip(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }

        static void Popup(Vector3 point, string text, Color color)
        {
            var mesh = MakeText("Popup", text, 0.05f, color);
            mesh.transform.position = point + Vector3.up * 0.25f;
            mesh.gameObject.AddComponent<ScoreFloater>();
        }

        static bool SegmentNear(Vector3 a, Vector3 b, Vector3 point, float radius)
        {
            Vector3 ab = b - a;
            float length = ab.magnitude;
            if (length < 0.0001f)
                return (a - point).sqrMagnitude <= radius * radius;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / (length * length));
            Vector3 closest = a + ab * t;
            return (closest - point).sqrMagnitude <= radius * radius;
        }
    }

    public sealed class ModePlate : MonoBehaviour
    {
        public AimMode Mode;
        public Renderer Renderer;
        public Transform Label;

        public void SetHot(bool hot)
        {
            if (Renderer != null)
                Renderer.sharedMaterial = hot ? VoidRaidMaterials.PanelHot : VoidRaidMaterials.Panel;
        }

        public void Face(Vector3 eye)
        {
            Vector3 dir = eye - transform.position;
            dir.y *= 0.35f;
            if (dir.sqrMagnitude < 0.001f)
                return;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

    public sealed class ScoreFloater : MonoBehaviour
    {
        float _age;
        Vector3 _start;

        void Start()
        {
            _start = transform.position;
        }

        void Update()
        {
            _age += Time.deltaTime;
            transform.position = _start + Vector3.up * (_age * 0.7f);
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 dir = cam.transform.position - transform.position;
                if (dir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(dir);
            }
            if (_age > 0.75f)
                Destroy(gameObject);
        }
    }
}
