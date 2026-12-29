using UnityEngine;

namespace Ridas.OreMonitor
{
    // Phoenix PlayerBlockPicker.selectFaceDir. A selected face is the adjacent air cell.
    public static class OreMonitorPlacement
    {
        public static Vector3 Normal(int flags)
        {
            switch (flags & 63)
            {
                case 1: return Vector3.up;
                case 2: return Vector3.down;
                case 4: return Vector3.forward;
                case 8: return Vector3.back;
                case 16: return Vector3.right;
                case 32: return Vector3.left;
                default: return Vector3.zero;
            }
        }
        public static bool Allowed(bool ore, bool empty, int face, long dx, long dy, long dz)
        {
            var n = Normal(face);
            return ore && empty && face > 0 && face <= 32 && n != Vector3.zero &&
                dx == (int)n.x && dy == (int)n.y && dz == (int)n.z;
        }
        public static Vector3 Pivot(Vector3 cellCorner, Vector3 normal) =>
            cellCorner + Vector3.one * .5f - normal * .5f;

        // Direction of the text's top edge. A yaw step is one native rotate step, and the game counts down for clockwise.
        public static Vector3 Up(Vector3 normal, int yaw)
        {
            var up = normal.y == 0 ? Vector3.up : Vector3.forward;
            for (int i = yaw & 3; i > 0; i--) up = Vector3.Cross(up, normal);
            return up;
        }
        // Text stands upright on a wall. On top and bottom faces it turns towards the player who places the monitor.
        public static int Yaw(Vector3 normal, Vector3 viewUp)
        {
            int best = 0;
            if (normal.y != 0)
                for (int i = 1; i < 4; i++)
                    if (Vector3.Dot(Up(normal, i), viewUp) > Vector3.Dot(Up(normal, best), viewUp) + 1e-4f) best = i;
            return best;
        }
        // Native cube flags: outward face in bits 0-5, quarter turn in bits 6-7.
        public static byte Flags(int face, int yaw) => (byte)(face & 63 | (yaw & 3) << 6);
        public static Quaternion Rotation(Vector3 normal, int yaw) => Quaternion.LookRotation(normal, Up(normal, yaw));
    }
}
