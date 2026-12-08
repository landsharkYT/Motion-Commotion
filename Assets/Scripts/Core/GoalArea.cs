using System;

namespace MotionCommotion.Core
{
    public readonly struct GoalArea
    {
        public readonly double Left, Bottom, Right, Top;
        public GoalArea(double left, double bottom, double right, double top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }
        public bool Overlaps(double x, double y, double radius)
        {
            double dx = x - Math.Max(Left, Math.Min(Right, x)), dy = y - Math.Max(Bottom, Math.Min(Top, y));
            return dx * dx + dy * dy <= radius * radius;
        }
        public bool Crossed(double ax, double ay, double bx, double by, double radius)
        {
            if (Overlaps(ax, ay, radius) || Overlaps(bx, by, radius))
                return true;
            if (Intersects(ax, ay, bx, by, Left - radius, Bottom, Right + radius, Top) ||
                Intersects(ax, ay, bx, by, Left, Bottom - radius, Right, Top + radius))
                return true;
            return NearCorner(ax, ay, bx, by, Left, Bottom, radius) ||
                NearCorner(ax, ay, bx, by, Left, Top, radius) ||
                NearCorner(ax, ay, bx, by, Right, Bottom, radius) ||
                NearCorner(ax, ay, bx, by, Right, Top, radius);
        }
        private static bool Intersects(double ax, double ay, double bx, double by, double left, double bottom,
                                       double right, double top)
        {
            double first = 0, last = 1;
            return Clip(ax, bx - ax, left, right, ref first, ref last) &&
                Clip(ay, by - ay, bottom, top, ref first, ref last);
        }
        private static bool Clip(double origin, double delta, double min, double max, ref double first,
                                 ref double last)
        {
            if (delta == 0)
                return origin >= min && origin <= max;
            double a = (min - origin) / delta, b = (max - origin) / delta;
            first = Math.Max(first, Math.Min(a, b));
            last = Math.Min(last, Math.Max(a, b));
            return first <= last;
        }
        private static bool NearCorner(double ax, double ay, double bx, double by, double x, double y,
                                       double radius)
        {
            double dx = bx - ax, dy = by - ay, length = dx * dx + dy * dy;
            double t = length == 0 ? 0 : Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / length));
            double ex = ax + t * dx - x, ey = ay + t * dy - y;
            return ex * ex + ey * ey <= radius * radius;
        }
    }
}
