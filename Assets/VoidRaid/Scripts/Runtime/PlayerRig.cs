using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace VoidRaid
{
    public struct HandAim
    {
        public bool Tracked;
        public Vector3 Origin;
        public Vector3 Forward;
        public bool FireEdge;
    }

    /// <summary>
    /// Tracked head and two controllers when an OpenXR display is running.
    /// Mouse and keyboard when it is not. Quest 3 over Link shows up as an OpenXR HMD
    /// with Touch-style controllers; this rig does not special-case the headset brand.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerRig : MonoBehaviour
    {
        public bool XrActive { get; private set; }
        public Transform Head { get; private set; }
        public HandAim Primary { get; private set; }
        public HandAim Secondary { get; private set; }
        public bool ToggleEdge { get; private set; }
        public bool SkyEdge { get; private set; }
        public bool HorizonEdge { get; private set; }
        public bool RestartEdge { get; private set; }
        public bool ConfirmEdge { get; private set; }
        public float Strafe { get; private set; }
        public bool CrouchHeld { get; private set; }

        Transform _origin;
        Transform _offset;
        Transform _left;
        Transform _right;
        Transform _reticle;
        float _yaw;
        float _pitch = 8f;
        bool _rightWas;
        bool _leftWas;
        bool _primaryWas;
        bool _cursorLocked;

        static readonly InputFeatureUsage<Vector3> AimPosition = new InputFeatureUsage<Vector3>("aimPosition");
        static readonly InputFeatureUsage<Quaternion> AimRotation = new InputFeatureUsage<Quaternion>("aimRotation");

        public void Build()
        {
            _origin = new GameObject("Player Origin").transform;
            _origin.SetParent(transform, false);
            _offset = new GameObject("Camera Offset").transform;
            _offset.SetParent(_origin, false);

            var camGo = new GameObject("Head");
            camGo.transform.SetParent(_offset, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0.35f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.016f, 0.03f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";
            Head = camGo.transform;

            _reticle = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _reticle.name = "Reticle";
            _reticle.SetParent(Head, false);
            _reticle.localPosition = new Vector3(0f, 0f, 0.85f);
            _reticle.localScale = Vector3.one * 0.008f;
            var reticleCol = _reticle.GetComponent<Collider>();
            if (reticleCol != null)
                Destroy(reticleCol);
            VoidRaidMaterials.Ensure();
            _reticle.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.BoltPlayer;

            _right = MakeHand("Right Hand");
            _left = MakeHand("Left Hand");
            ToneSynth.Ensure(transform);
        }

        Transform MakeHand(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_offset, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Grip";
            body.transform.SetParent(root, false);
            body.transform.localScale = new Vector3(0.05f, 0.04f, 0.1f);
            body.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            StripCollider(body);
            body.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.Accent;

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "Barrel";
            barrel.transform.SetParent(root, false);
            barrel.transform.localScale = new Vector3(0.012f, 0.012f, 0.16f);
            barrel.transform.localPosition = new Vector3(0f, 0.01f, 0.12f);
            StripCollider(barrel);
            barrel.GetComponent<Renderer>().sharedMaterial = VoidRaidMaterials.BoltPlayer;
            root.gameObject.SetActive(false);
            return root;
        }

        static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }

        void Update()
        {
            ToggleEdge = false;
            SkyEdge = false;
            HorizonEdge = false;
            RestartEdge = false;
            ConfirmEdge = false;

            bool display = DisplayRunning();
            Vector3 trackingLift = ResolveTrackingLift();
            XrActive = display && HeadTracked();
            QualitySettings.vSyncCount = XrActive ? 0 : 1;

            _right.gameObject.SetActive(XrActive);
            _left.gameObject.SetActive(XrActive);
            if (_reticle != null)
                _reticle.gameObject.SetActive(!XrActive);

            if (XrActive)
                SampleXr(trackingLift);
            else
                SampleDesktop();

            _origin.position = new Vector3(
                Mathf.Clamp(_origin.position.x + Strafe * 2.4f * Time.deltaTime, -3.1f, 3.1f),
                0f,
                0f);
        }

        void SampleXr(Vector3 trackingLift)
        {
            _offset.localPosition = trackingLift;
            ApplyHead();
            bool rightFire = SampleHand(XRNode.RightHand, _right, out var right);
            bool leftFire = SampleHand(XRNode.LeftHand, _left, out var left);
            Primary = right;
            Primary.FireEdge = rightFire && !_rightWas;
            _rightWas = rightFire;
            Secondary = left;
            Secondary.FireEdge = leftFire && !_leftWas;
            _leftWas = leftFire;

            bool primary = ButtonDown(XRNode.RightHand) || ButtonDown(XRNode.LeftHand);
            ToggleEdge = primary && !_primaryWas;
            _primaryWas = primary;

            Strafe = Stick(XRNode.RightHand).x + Stick(XRNode.LeftHand).x;
            Strafe = Mathf.Clamp(Strafe, -1f, 1f);
            CrouchHeld = Head != null && Head.position.y < 1.15f;
            SkyEdge = false;
            HorizonEdge = false;
            RestartEdge = SecondaryButton(XRNode.RightHand) || SecondaryButton(XRNode.LeftHand);
            ConfirmEdge = false;
            ReadKeyboardEdges();
        }

        void SampleDesktop()
        {
            _offset.localPosition = Vector3.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                _cursorLocked = false;
            if (Input.GetMouseButtonDown(0))
                _cursorLocked = true;
            Cursor.lockState = _cursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !_cursorLocked;

            if (_cursorLocked)
            {
                _yaw += Input.GetAxis("Mouse X") * 4.2f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 3.2f, -80f, 80f);
            }
            _origin.rotation = Quaternion.Euler(0f, _yaw, 0f);
            float eye = Input.GetKey(KeyCode.C) ? 0.95f : 1.65f;
            Head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            Head.localPosition = new Vector3(0f, eye, 0.35f);
            CrouchHeld = Input.GetKey(KeyCode.C);

            Strafe = Input.GetAxis("Horizontal");
            bool fire = _cursorLocked && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space));
            // Holding space repeats slowly via GetKey in the match cooldown; edge is the click/press.
            if (Input.GetKeyDown(KeyCode.Space))
                fire = true;

            Vector3 forward = Head.forward;
            Primary = new HandAim
            {
                Tracked = true,
                Origin = Head.position + forward * 0.15f,
                Forward = forward,
                FireEdge = fire
            };
            Secondary = default;
            ReadKeyboardEdges();
#else
            Primary = new HandAim
            {
                Tracked = true,
                Origin = Head.position + Head.forward * 0.15f,
                Forward = Head.forward,
                FireEdge = false
            };
            Secondary = default;
            Strafe = 0f;
#endif
        }

        void ReadKeyboardEdges()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            SkyEdge = Input.GetKeyDown(KeyCode.Alpha1);
            HorizonEdge = Input.GetKeyDown(KeyCode.Alpha2);
            if (Input.GetKeyDown(KeyCode.Tab))
                ToggleEdge = true;
            if (Input.GetKeyDown(KeyCode.R))
                RestartEdge = true;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                ConfirmEdge = true;
#endif
        }

        void ApplyHead()
        {
            var head = Device(XRNode.CenterEye);
            if (!head.isValid)
                head = Device(XRNode.Head);
            if (!head.isValid)
                return;
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out var pos) &&
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot))
            {
                Head.localPosition = pos;
                Head.localRotation = rot;
            }
        }

        bool SampleHand(XRNode node, Transform visual, out HandAim aim)
        {
            aim = default;
            var device = Device(node);
            if (!device.isValid)
                return false;
            device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
            if (!tracked)
                return false;

            Vector3 pos;
            Quaternion rot;
            bool haveAim = device.TryGetFeatureValue(AimPosition, out pos) &&
                           device.TryGetFeatureValue(AimRotation, out rot) &&
                           pos.sqrMagnitude > 0.0001f;
            if (!haveAim)
            {
                if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out pos) ||
                    !device.TryGetFeatureValue(CommonUsages.deviceRotation, out rot))
                    return false;
                // Grip pose points along the handle. Pitch it so the barrel aims where the hand points.
                rot = rot * Quaternion.Euler(40f, 0f, 0f);
            }

            visual.localPosition = pos;
            visual.localRotation = rot;
            Vector3 forward = visual.forward;
            aim = new HandAim
            {
                Tracked = true,
                Origin = visual.position + forward * 0.18f,
                Forward = forward,
                FireEdge = false
            };

            float trigger = 0f;
            device.TryGetFeatureValue(CommonUsages.trigger, out trigger);
            if (trigger < 0.2f && device.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
                trigger = pressed ? 1f : 0f;
            return trigger > 0.65f;
        }

        static bool ButtonDown(XRNode node)
        {
            var device = Device(node);
            return device.isValid &&
                   device.TryGetFeatureValue(CommonUsages.primaryButton, out bool down) &&
                   down;
        }

        static bool SecondaryButton(XRNode node)
        {
            var device = Device(node);
            return device.isValid &&
                   device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool down) &&
                   down;
        }

        static Vector2 Stick(XRNode node)
        {
            var device = Device(node);
            if (!device.isValid)
                return Vector2.zero;
            device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis);
            return axis;
        }

        static bool HeadTracked()
        {
            var head = Device(XRNode.CenterEye);
            if (!head.isValid)
                head = Device(XRNode.Head);
            if (!head.isValid)
                return false;
            head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
            return tracked;
        }

        static InputDevice Device(XRNode node)
        {
            return InputDevices.GetDeviceAtXRNode(node);
        }

        static bool DisplayRunning()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            for (int i = 0; i < displays.Count; i++)
            {
                if (displays[i].running)
                    return true;
            }
            return false;
        }

        static Vector3 ResolveTrackingLift()
        {
            var inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            bool sawDeviceOrigin = false;
            bool sawFloor = false;
            for (int i = 0; i < inputs.Count; i++)
            {
                var subsystem = inputs[i];
                if (!subsystem.running)
                    continue;
                if (!subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                    subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
                var mode = subsystem.GetTrackingOriginMode();
                if (mode == TrackingOriginModeFlags.Floor || mode == TrackingOriginModeFlags.Unbounded)
                    sawFloor = true;
                else if (mode == TrackingOriginModeFlags.Device)
                    sawDeviceOrigin = true;
            }
            // Floor and stage origins already report a standing eye height. Device origin does not.
            if (sawDeviceOrigin && !sawFloor)
                return new Vector3(0f, 1.6f, 0f);
            return Vector3.zero;
        }

        public void NudgeDesktopPitch(AimMode mode)
        {
            if (XrActive)
                return;
            _pitch = mode == AimMode.Skyward ? -32f : 6f;
        }
    }
}
