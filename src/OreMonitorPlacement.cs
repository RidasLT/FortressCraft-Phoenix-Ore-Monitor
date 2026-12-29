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
        public static Quaternion Rotation(Vector3 normal) =>
            Quaternion.LookRotation(normal, normal.y == 0 ? Vector3.up : Vector3.forward);
    }
}
