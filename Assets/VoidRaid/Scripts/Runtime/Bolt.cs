using UnityEngine;

namespace VoidRaid
{
    public enum BoltOwner
    {
        Player,
        Alien
    }

    public sealed class Bolt : MonoBehaviour
    {
        public BoltOwner Owner;
        public Vector3 Velocity;
        public float Age;

        public static Bolt Spawn(Vector3 origin, Vector3 direction, BoltOwner owner)
        {
            VoidRaidMaterials.Ensure();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = owner == BoltOwner.Player ? "Player Bolt" : "Alien Bolt";
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = owner == BoltOwner.Player
                ? VoidRaidMaterials.BoltPlayer
                : VoidRaidMaterials.BoltAlien;

            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction);
            float speed = owner == BoltOwner.Player ? 36f : 8.2f;
            go.transform.localScale = owner == BoltOwner.Player
                ? new Vector3(0.045f, 0.045f, 0.28f)
                : new Vector3(0.09f, 0.09f, 0.22f);

            var bolt = go.AddComponent<Bolt>();
            bolt.Owner = owner;
            bolt.Velocity = direction.normalized * speed;
            return bolt;
        }

        void Update()
        {
            Age += Time.deltaTime;
            if (Age > 3.2f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 next = transform.position + Velocity * Time.deltaTime;
            Vector3 delta = next - transform.position;
            float distance = delta.magnitude;
            if (distance > 0.0001f)
            {
                int mask = Owner == BoltOwner.Player ? GameLayers.PlayerShotMask : GameLayers.AlienShotMask;
                if (Physics.Raycast(transform.position, delta / distance, out var hit, distance, mask, QueryTriggerInteraction.Ignore))
                {
                    transform.position = hit.point;
                    Resolve(hit);
                    return;
                }
            }

            if (Owner == BoltOwner.Alien && VoidRaidMatch.Instance != null &&
                VoidRaidMatch.Instance.TryHitPlayer(transform.position, next))
            {
                VoidRaidMatch.Instance.PlayerStruck();
                Destroy(gameObject);
                return;
            }

            transform.position = next;
            if (Owner == BoltOwner.Alien && transform.position.z < 0.55f)
            {
                Destroy(gameObject);
                return;
            }
            if (transform.position.y < -0.2f || transform.position.z < -2f || transform.position.z > 40f)
                Destroy(gameObject);
        }

        void Resolve(RaycastHit hit)
        {
            var alien = hit.collider.GetComponentInParent<VoxelAlien>();
            if (alien != null && Owner == BoltOwner.Player && alien.Alive)
            {
                VoidRaidMatch.ReportAlienShot(alien, hit.point);
                Destroy(gameObject);
                return;
            }

            var brick = hit.collider.GetComponent<BulkBrick>();
            if (brick != null)
            {
                brick.Damage();
                Destroy(gameObject);
                return;
            }

            Destroy(gameObject);
        }
    }
}
