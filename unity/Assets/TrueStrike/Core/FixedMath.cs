namespace TrueStrike.Core
{
    /// <summary>
    /// Integer-only math so the simulation gives identical results on every machine,
    /// which rollback netcode and replays depend on. Distances are millimetres and
    /// unit vectors are scaled by <see cref="One"/>.
    /// </summary>
    public static class FixedMath
    {
        public const int One = 1000;

        public static long ISqrt(long n)
        {
            if (n <= 0) return 0;
            long x = n;
            long y = (x + 1) / 2;
            while (y < x)
            {
                x = y;
                y = (x + n / x) / 2;
            }
            return x;
        }

        public static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public static int Abs(int v)
        {
            return v < 0 ? -v : v;
        }
    }

    /// <summary>A point or vector on the arena floor. X is right, Z is forward, in millimetres.</summary>
    public struct Vec2
    {
        public int X;
        public int Z;

        public Vec2(int x, int z)
        {
            X = x;
            Z = z;
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Z + b.Z); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Z - b.Z); }
        public static Vec2 operator -(Vec2 a) { return new Vec2(-a.X, -a.Z); }
        public static bool operator ==(Vec2 a, Vec2 b) { return a.X == b.X && a.Z == b.Z; }
        public static bool operator !=(Vec2 a, Vec2 b) { return !(a == b); }

        public override bool Equals(object obj) { return obj is Vec2 v && v == this; }
        public override int GetHashCode() { return X * 73856093 ^ Z * 19349663; }
        public override string ToString() { return "(" + X + ", " + Z + ")"; }

        public long LengthSquared { get { return (long)X * X + (long)Z * Z; } }
        public int Length { get { return (int)FixedMath.ISqrt(LengthSquared); } }

        /// <summary>Scales a unit vector (length One) to the given length in millimetres.</summary>
        public Vec2 ScaleUnit(int lengthMm)
        {
            return new Vec2((int)((long)X * lengthMm / FixedMath.One), (int)((long)Z * lengthMm / FixedMath.One));
        }

        /// <summary>Unit vector scaled by One. A zero vector returns forward (+Z).</summary>
        public Vec2 Normalized()
        {
            long len = FixedMath.ISqrt(LengthSquared);
            if (len == 0) return new Vec2(0, FixedMath.One);
            return new Vec2((int)((long)X * FixedMath.One / len), (int)((long)Z * FixedMath.One / len));
        }

        /// <summary>The vector rotated 90 degrees clockwise seen from above: forward becomes right.</summary>
        public Vec2 RightOf()
        {
            return new Vec2(Z, -X);
        }

        /// <summary>Dot product of this vector with a unit vector, in millimetres.</summary>
        public int DotUnit(Vec2 unit)
        {
            return (int)(((long)X * unit.X + (long)Z * unit.Z) / FixedMath.One);
        }
    }
}
