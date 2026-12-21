using UnityEngine;

namespace VoidRaid
{
    /// <summary>
    /// Maps a grid slot into the world for either aim mode.
    /// Combat does not change with the mode: aliens still march, step toward the defensive line,
    /// and fire at that line. Only the sheet they stand on changes.
    /// </summary>
    public static class PlayfieldLayout
    {
        public const int Columns = 8;
        public const int Rows = 4;
        public const float ColumnSpacing = 1.2f;
        public const float MarchLimit = 5.55f;
        public const float AdvanceStep = 0.78f;

        // Shared aim point on the defensive line. Alien shots fly here in both modes.
        public static Vector3 DefensivePoint(float columnX)
        {
            return new Vector3(columnX, 1.15f, 1.55f);
        }

        public static float ColumnX(int column, float march)
        {
            return (column - (Columns - 1) * 0.5f) * ColumnSpacing + march;
        }

        public static Vector3 Position(AimMode mode, int column, int row, float march, float advance)
        {
            float x = ColumnX(column, march);
            if (mode == AimMode.Horizon)
            {
                // Eye-level sheet. Rows stack a short band around 1.4 m. Advance walks them toward the player.
                float z = 11.2f - advance;
                float y = 0.78f + row * 0.42f;
                return new Vector3(x, y, z);
            }

            // Overhead sheet. Advance walks the front rank down and toward the line.
            Vector3 approach = new Vector3(0f, -0.45f, -0.89f);
            Vector3 rowLift = new Vector3(0f, 0.72f, -0.22f);
            Vector3 front = new Vector3(0f, 5.35f, 9.1f) + approach * advance;
            return front + new Vector3(x, 0f, 0f) + rowLift * (row + 0.15f);
        }

        public static bool ReachedLine(AimMode mode, Vector3 position)
        {
            if (mode == AimMode.Horizon)
                return position.z <= 3.2f;
            return position.z <= 3.45f && position.y <= 2.65f;
        }
    }
}
