using System;

namespace RhythmCut
{
    // Stage coordinates are 1600 x 900, with Y increasing down the playfield.
    public struct Point2
    {
        public float X, Y;
        public Point2(float x, float y) { X = x; Y = y; }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y); } }
        public Point2 Unit { get { float len = Length; return len > .0001f ? this * (1f / len) : new Point2(); } }
        public Point2 Normal { get { return new Point2(-Y, X); } }
        public Point2 Rotate(float radians)
        {
            Point2 d = Polar(radians);
            return new Point2(d.X * X - d.Y * Y, d.Y * X + d.X * Y);
        }
        public static Point2 Polar(float angle) { return new Point2((float)Math.Cos(angle), (float)Math.Sin(angle)); }
        public static float Dot(Point2 a, Point2 b) { return a.X * b.X + a.Y * b.Y; }
        public static Point2 operator +(Point2 a, Point2 b) { return new Point2(a.X + b.X, a.Y + b.Y); }
        public static Point2 operator -(Point2 a, Point2 b) { return new Point2(a.X - b.X, a.Y - b.Y); }
        public static Point2 operator *(Point2 p, float t) { return new Point2(p.X * t, p.Y * t); }
    }

    public static class CutGeometry
    {
        // The roots are deliberately not clamped. A root outside [0, 1] belongs
        // to the infinite line and must not create a new crossing this frame.
        public static bool Crossings(Point2 start, Point2 end, Point2 center, float radius,
                                     out float enter, out float exit)
        {
            enter = exit = 0;
            Point2 delta = end - start;
            Point2 fromCenter = start - center;
            double a = Point2.Dot(delta, delta);
            if (a < .00001) return false;
            double b = Point2.Dot(fromCenter, delta);
            double c = Point2.Dot(fromCenter, fromCenter) - radius * radius;
            double discriminant = b * b - a * c;
            if (discriminant <= 0) return false;
            double root = Math.Sqrt(discriminant);
            enter = (float)((-b - root) / a);
            exit = (float)((-b + root) / a);
            return enter <= 1 && exit >= 0;
        }

        // Slab intersection is also valid for a swipe that spans the entire jacket in one sample.
        public static bool Square(Point2 start, Point2 end, Point2 center, float halfWidth,
                                  float rotation, out float enter, out float exit)
        {
            Point2 p = (start - center).Rotate(-rotation);
            Point2 d = (end - start).Rotate(-rotation);
            enter = float.NegativeInfinity;
            exit = float.PositiveInfinity;
            return d.Length > .001f && ClipAxis(p.X, d.X, halfWidth, ref enter, ref exit)
                   && ClipAxis(p.Y, d.Y, halfWidth, ref enter, ref exit)
                   && enter <= 1 && exit >= 0 && enter < exit;
        }

        static bool ClipAxis(float origin, float delta, float extent, ref float enter, ref float exit)
        {
            if (Math.Abs(delta) < .0001f) return Math.Abs(origin) < extent;
            float a = (-extent - origin) / delta;
            float b = (extent - origin) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter < exit;
        }

        // Clip the textured square on the exact chord. Coordinates remain in
        // the original record's space, so the grooves and label stay aligned.
        public static int ClipSide(Point2[] square, Point2[] result, Point2 entry, Point2 normal)
        {
            int count = 0;
            Point2 previous = square[3];
            float a = Point2.Dot(previous - entry, normal);
            for (int i = 0; i < 4; ++i)
            {
                Point2 current = square[i];
                float b = Point2.Dot(current - entry, normal);
                if ((a < 0) != (b < 0))
                    result[count++] = previous + (current - previous) * (a / (a - b));
                if (b >= 0) result[count++] = current;
                previous = current;
                a = b;
            }
            return count;
        }
    }
}
