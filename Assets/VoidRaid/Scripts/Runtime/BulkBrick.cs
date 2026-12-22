using UnityEngine;

namespace VoidRaid
{
    public sealed class BulkBrick : MonoBehaviour
    {
        int _hp = 2;

        public void Damage()
        {
            _hp--;
            if (_hp > 0)
            {
                transform.localScale *= 0.72f;
                return;
            }
            var col = GetComponent<Collider>();
            if (col != null)
                col.enabled = false;
            var renderer = GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = false;
        }
    }

    public static class Bulkheads
    {
        public static Transform Build(Transform parent)
        {
            VoidRaidMaterials.Ensure();
            var root = new GameObject("Bulkheads").transform;
            root.SetParent(parent, false);
            float[] xs = { -3.15f, -1.05f, 1.05f, 3.15f };
            for (int i = 0; i < xs.Length; i++)
                BuildOne(root, xs[i]);
            return root;
        }

        static void BuildOne(Transform parent, float x)
        {
            const int width = 4;
            const int height = 8;
            const float cell = 0.3f;
            var root = new GameObject("Bulkhead").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(x, 0f, 2.55f);
            for (int iy = 0; iy < height; iy++)
            {
                for (int ix = 0; ix < width; ix++)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "Brick";
                    cube.transform.SetParent(root, false);
                    cube.transform.localScale = Vector3.one * (cell * 0.92f);
                    cube.transform.localPosition = new Vector3(
                        (ix - (width - 1) * 0.5f) * cell,
                        cell * 0.5f + iy * cell,
                        0f);
                    cube.layer = GameLayers.Barrier;
                    var renderer = cube.GetComponent<Renderer>();
                    renderer.sharedMaterial = VoidRaidMaterials.Bulk;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    cube.AddComponent<BulkBrick>();
                }
            }
        }
    }
}
