using UnityEngine;

namespace VoidRaid
{
    /// <summary>
    /// Where the player looks, and where the raid sits. Same combat rules either way.
    /// Skyward: the formation is overhead and shots come down toward the line.
    /// Horizon: the formation is an eye-level sheet and shots travel flat.
    /// </summary>
    public enum AimMode
    {
        Skyward = 0,
        Horizon = 1
    }

    /// <summary>
    /// In-memory choice for this play session (one Editor Play press, or one built player process).
    /// Restarts inside the match keep it. Stopping Play clears it, because Unity reloads the domain.
    /// </summary>
    public static class ArcadeSession
    {
        public static bool AimChosen { get; private set; }
        public static AimMode AimMode { get; private set; } = AimMode.Horizon;

        public static void SetAimMode(AimMode mode)
        {
            AimMode = mode;
            AimChosen = true;
        }
    }

    /// <summary>
    /// One arcade cabinet. This slice only registers Void Raid. A later cabinet implements the
    /// same interface and registers an id; CabinetHost is the only thing that mounts one.
    /// </summary>
    public interface IArcadeCabinet
    {
        string CabinetId { get; }
        string DisplayName { get; }
        void Mount(Transform root);
        void Dismount();
    }

    /// <summary>
    /// Scene entry. The Void Raid scene has one of these. If a scene is empty, the runtime
    /// hook below still boots the same cabinet.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CabinetHost : MonoBehaviour
    {
        [SerializeField] string cabinetId = "void-raid";

        IArcadeCabinet _cabinet;

        void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 1;
            Physics.IgnoreLayerCollision(GameLayers.Debris, GameLayers.Alien, true);
            Physics.IgnoreLayerCollision(GameLayers.Debris, GameLayers.Barrier, true);
            Physics.IgnoreLayerCollision(GameLayers.Debris, GameLayers.Debris, true);

            if (GetComponent<VoidRaidMatch>() == null && cabinetId == VoidRaidMatch.Id)
                gameObject.AddComponent<VoidRaidMatch>();
        }

        public void Mount(IArcadeCabinet cabinet)
        {
            if (_cabinet != null)
                _cabinet.Dismount();
            _cabinet = cabinet;
            _cabinet.Mount(transform);
        }

        void OnDestroy()
        {
            if (_cabinet != null)
                _cabinet.Dismount();
            _cabinet = null;
        }
    }

    static class CabinetAutoBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<CabinetHost>() != null)
                return;
            var go = new GameObject("Cabinet Host");
            go.AddComponent<CabinetHost>();
        }
    }

    public static class GameLayers
    {
        public const int Alien = 6;
        public const int Barrier = 7;
        public const int Debris = 8;
        public const int Ui = 5;

        public static readonly int PlayerShotMask = (1 << Alien) | (1 << Barrier) | (1 << 0);
        public static readonly int AlienShotMask = (1 << Barrier) | (1 << 0);
        public static readonly int MenuMask = 1 << Ui;
    }
}
