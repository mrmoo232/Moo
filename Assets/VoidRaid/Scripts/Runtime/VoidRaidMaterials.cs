using UnityEngine;

namespace VoidRaid
{
    public static class VoidRaidMaterials
    {
        public static Material Hull { get; private set; }
        public static Material Accent { get; private set; }
        public static Material Floor { get; private set; }
        public static Material Line { get; private set; }
        public static Material Bulk { get; private set; }
        public static Material BoltPlayer { get; private set; }
        public static Material BoltAlien { get; private set; }
        public static Material Panel { get; private set; }
        public static Material PanelHot { get; private set; }
        public static Material Firework { get; private set; }
        public static Material Post { get; private set; }

        static Shader _unlit;
        static Shader _particle;

        public static void Ensure()
        {
            if (Hull != null)
                return;

            _unlit = Shader.Find("VoidRaid/Unlit");
            if (_unlit == null)
                _unlit = Shader.Find("Unlit/Color");
            if (_unlit == null)
                _unlit = Shader.Find("Sprites/Default");

            _particle = Shader.Find("VoidRaid/Particle");
            if (_particle == null)
                _particle = Shader.Find("Legacy Shaders/Particles/Additive");
            if (_particle == null)
                _particle = Shader.Find("Particles/Additive");
            if (_particle == null)
                _particle = _unlit;

            Hull = Make(new Color(0.08f, 0.22f, 0.28f));
            Accent = Make(new Color(0.35f, 0.82f, 0.78f));
            Floor = Make(new Color(0.07f, 0.08f, 0.11f));
            Line = Make(new Color(0.35f, 0.95f, 1f));
            Bulk = Make(new Color(0.22f, 0.18f, 0.14f));
            BoltPlayer = Make(new Color(0.55f, 1f, 0.95f));
            BoltAlien = Make(new Color(1f, 0.42f, 0.28f));
            Panel = Make(new Color(0.10f, 0.12f, 0.18f));
            PanelHot = Make(new Color(0.15f, 0.55f, 0.62f));
            Post = Make(new Color(0.18f, 0.10f, 0.28f));
            Firework = new Material(_particle);
            Paint(Firework, Color.white);
            Firework.enableInstancing = false;
        }

        public static Material MakePrism()
        {
            Ensure();
            var mat = Make(Color.white);
            return mat;
        }

        public static void Paint(Material material, Color color)
        {
            if (material == null)
                return;
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            material.color = color;
        }

        static Material Make(Color color)
        {
            var mat = new Material(_unlit);
            Paint(mat, color);
            mat.enableInstancing = true;
            return mat;
        }
    }
}
