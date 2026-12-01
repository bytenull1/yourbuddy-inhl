using System;

namespace UnityEngine
{
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
        public static Vector3 zero => new(0f, 0f, 0f);
        public static Vector3 one => new(1f, 1f, 1f);
        public static Vector3 up => new(0f, 1f, 0f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
    }

    public struct Bounds(Vector3 center, Vector3 size)
    {
        public Vector3 center = center;
        public Vector3 extents = size * 0.5f;
        public Vector3 size => extents * 2f;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;

        public bool Intersects(Bounds other) =>
            min.x <= other.max.x && max.x >= other.min.x &&
            min.y <= other.max.y && max.y >= other.min.y &&
            min.z <= other.max.z && max.z >= other.min.z;
    }

    public static class Mathf
    {
        public static float Abs(float v) => MathF.Abs(v);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
    }
}
