using System;
using System.Diagnostics;
using System.Numerics;
using ImGuiNET;

// Range follow owns a world-space point. While it is locked, even turning
// completely away changes only its projection, never its coordinates.
internal sealed partial class LineAnchor
{
    // Same units as Frame.Hunter and the existing 110-unit chest offset.
    internal const float Outer39 = 720f, Inner39 = 500f;
    private const float Teleport39 = 1450f;
    private const float Cooldown39 = 600f, Out39 = 180f, In39 = 190f;
    private const int Quick39 = 1500, Merge39 = 400, Cut39 = 240;
    private Vector3 lastHunter39;
    private long sampled39, onset39, leaving39, landed39, rising39;
    private int interval39, entry39;
    private float scale39;

    public readonly partial struct Plane
    {
        // Bounds26 also covers the next-line preview. Leave extra room for
        // the end ornaments and fade at the active viewport (not the bars).
        internal float Edge39(float width, Vector2 size)
        {
            if (!(p.W > 32f + MathF.Abs(x.W) * (width * .5f + 1.9f) + MathF.Abs(y.W) * 2.2f)) return 0f;
            var box = Bounds26(width + 1f, size);
            var origin = offset / size;
            float room = MathF.Min(MathF.Min(box.X - origin.X, 1f + origin.X - box.Z),
                                   MathF.Min(box.Y - origin.Y, 1f + origin.Y - box.W));
            return float.IsFinite(room) ? Ease(room / .028f) : 0f;
        }
    }

    private static float Millis39(long ticks) => ticks * (1000f / Stopwatch.Frequency);

    private static float Flat39(Vector3 delta) => delta.X * delta.X + delta.Z * delta.Z;

    private static Vector4 VisibleBox39(Plane plane, Vector2 size, float width)
    {
        if (plane.Opacity(width, out _) < .55f || plane.Edge39(width, size) < .95f) return default;
        return plane.Bounds26(width + 1f, size);
    }

    // nextAt is the actual next onset, in ms relative to this line. Zero
    // means there is no reliable prediction (e.g. a live page observation).
    internal float Update39(int key, Vector3 hunter, Matrix4x4 view, Matrix4x4 projection,
        Vector2 size, float width, Vector4 hud, long stamp, double elapsed, int nextAt)
    {
        if (key == 0 || !float.IsFinite(hunter.LengthSquared() + size.LengthSquared() + width) ||
            size.X < 250 || size.Y < 180 || width <= 0 || !double.IsFinite(elapsed) ||
            MathF.Abs(projection.M11) < .001f || MathF.Abs(projection.M22) < .001f ||
            MathF.Abs(projection.M34) < .001f) return 0f;
        var vp = view * projection;
        float det = vp.GetDeterminant();
        if (!float.IsFinite(det) || MathF.Abs(det) < 1e-9f) return 0f;
        if (Key != 0 && (stamp < sampled39 ||
            Vector3.DistanceSquared(hunter, lastHunter39) > Teleport39 * Teleport39)) Key = 0;
        lastHunter39 = hunter;
        sampled39 = stamp;

        bool change = Key != key, present = Key != 0;
        bool far = present && Flat39(Point - hunter) > Outer39 * Outer39;
        bool recent = present && landed39 != 0 && Millis39(stamp - landed39) < Cooldown39;
        bool fast = nextAt > 0 && nextAt <= Quick39;
        if (change || FitWidth != width || scale39 != Scale)
        {
            long onset = stamp - (long)(elapsed * Stopwatch.Frequency / 1000.0);
            float gap = interval39 > 0 ? interval39 : Millis39(onset - onset39);
            bool quick = present && gap >= 0 && gap <= Quick39;
            bool reuse = false;
            if (present && !far && (!change || quick || recent))
            {
                // Re-check the incoming line's widest page at its own scale.
                var box = VisibleBox39(new Plane(this, vp, size, default, width), size, width);
                reuse = box.Z > box.X && !Touch26(box, hud);
            }
            if (!reuse)
            {
                var old = present ? VisibleBox39(new Plane(this, vp, size, default, FitWidth), size, FitWidth) : default;
                if (!Place39(key, hunter, view, projection, vp, size, width, hud, old,
                             quick || far || !change, fast || quick))
                {
                    Key = 0;
                    return 0f;
                }
                landed39 = present ? stamp : 0;
                far = false;
            }
            if (change)
            {
                onset39 = onset;
                entry39 = reuse ? 78 : 140;
                Theme = (int)((uint)key % 3u);
            }
            Key = key;
            scale39 = Scale;
            FitWidth = width;
            leaving39 = 0;
            rising39 = 0;
        }
        interval39 = nextAt;
        float left = nextAt > 0 ? nextAt - (float)elapsed : float.PositiveInfinity;
        if (left <= 0) return 0f;
        bool cut = nextAt > 0 && nextAt <= Cut39;
        float alpha = 1f;
        if (!cut && nextAt > 0)
        {
            // Fade before the boundary. Never delay the incoming text or
            // replay its first beat to finish a transition.
            alpha = Ease(((float)elapsed + 12f) / entry39) * Ease(left / (far ? 130f : 75f));
        }

        if (far || leaving39 != 0)
        {
            var old = VisibleBox39(new Plane(this, vp, size, default, width), size, width);
            bool readable = old.Z > old.X;
            if (leaving39 == 0 && readable && (left <= Merge39 || recent)) return alpha;
            if (leaving39 == 0) leaving39 = stamp;
            float age = Millis39(stamp - leaving39);
            if (readable && age < Out39) return alpha * (1f - Ease(age / Out39));

            // The new pose is sampled *now*, so a sprint or pan during the
            // fade cannot make a precomputed destination stale.
            if (!Place39(key, hunter, view, projection, vp, size, width, hud, old, true, fast))
            {
                Key = 0;
                return 0f;
            }
            rising39 = landed39 = stamp;
            leaving39 = 0;
        }
        if (!cut && rising39 != 0)
            alpha = Math.Min(alpha, Ease((Millis39(stamp - rising39) + 12f) / In39));
        return alpha;
    }

    private static float Roll39(ref uint state)
    {
        state = unchecked(state * 1664525u + 1013904223u);
        return (state >> 8) * (1f / 16777216f);
    }

    private static Vector3 Heading39(Vector3 forward, float degrees)
    {
        float theta = Math.Clamp(degrees, -75f, 75f) * (MathF.PI / 180f);
        return forward * MathF.Cos(theta) + Vector3.Cross(forward, Vector3.UnitY) * MathF.Sin(theta);
    }

    private bool Place39(int key, Vector3 hunter, Matrix4x4 view, Matrix4x4 projection, Matrix4x4 vp,
        Vector2 size, float width, Vector4 hud, Vector4 old, bool nearby, bool reserve)
    {
        if (!Matrix4x4.Invert(view, out var camera)) return false;
        var forward = Vector3.TransformNormal(Vector3.UnitZ * MathF.Sign(projection.M34), camera);
        forward.Y = 0;
        if (!float.IsFinite(forward.LengthSquared()) || forward.LengthSquared() < .0025f) return false;
        forward = Vector3.Normalize(forward);
        var right = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, camera));
        var down = Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitY, camera));
        if (!float.IsFinite(right.LengthSquared() + down.LengthSquared())) return false;
        var chest = Vector4.Transform(new Vector4(hunter + 110f * Vector3.UnitY, 1), vp);
        Vector4 actor = default;
        if (chest.W > 40f)
        {
            float u = .5f + .5f * chest.X / chest.W, v = .5f - .5f * chest.Y / chest.W;
            actor = new Vector4(u - .06f, v - .14f, u + .06f, v + .22f);
        }
        float lens = size.Y * .5f * MathF.Abs(projection.M22);
        float scale = Math.Min(size.Y, size.X * .64f);
        // The classic theme can introduce a wide preview on the very last
        // short line. Prefer sites that can also hold a full page, without
        // resizing the current text or changing its timing.
        float page = reserve ? 19.8f / MathF.Max(1f, Scale) : 0f;
        // A shoulder camera can put the hunter well off centre. Aim the
        // fallback arc through the lens axis, still inside the same sector.
        float side = Vector3.Dot(camera.Translation - hunter, Vector3.Cross(forward, Vector3.UnitY));
        float axis = MathF.Asin(Math.Clamp(side / 250f, -1f, 1f)) * (180f / MathF.PI);
        uint state = unchecked((uint)key * 2654435761u + session29 + (uint)sampled39);
        float best = float.PositiveInfinity;
        Vector3 spot = default;
        float unit = 0;
        for (int i = 0; i < 36; ++i)
        {
            // The final dozen samples narrow towards the camera axis to
            // leave room for 160% text, wide words and offset cameras.
            bool fallback = i >= 24;
            float degrees = fallback ? axis + (i % 3 - 1) * 15f : 150f * Roll39(ref state) - 75f;
            float radius = fallback ? 250f : 185f + (Inner39 - 185f) * Roll39(ref state);
            float y = fallback ? (i < 27 ? .26f : i < 30 ? .36f : i < 33 ? .69f : .49f)
                : (i % 4 == 0 ? .37f + .27f * Roll39(ref state) : .209f + .135f * Roll39(ref state));
            var point = hunter + Heading39(forward, degrees) * radius;
            // Solve only the height for a readable projected row. The XZ
            // direction and distance stay in the hunter-centred sector.
            var clip = Vector4.Transform(new Vector4(point, 1), vp);
            float ndc = 1f - 2f * y, divisor = vp.M22 - ndc * vp.M24;
            if (MathF.Abs(divisor) < .001f) continue;
            float height = (ndc * clip.W - clip.Y) / divisor;
            float depth = clip.W + height * vp.M24;
            if (!(depth > 120f) || !(MathF.Abs(height) < 1750f)) continue;
            point.Y += height;
            float em = Math.Clamp(19.7f * lens / depth, .029f * scale, .0365f * scale) * depth / lens;
            Point = point;
            Right = right * em;
            Down = down * em;
            var plane = new Plane(this, vp, size, default, width);
            if (!plane.Fits(width, true) || plane.Opacity(width, out _) < .93f) continue;
            var box = plane.Bounds26(width + 1f, size);
            if (!(box.X >= .077f && box.Z <= .923f && box.Y >= .1f && box.W <= .855f)) continue;
            float cost = (fallback ? 1.25f : 0f) + .75f * Roll39(ref state);
            if (page > width)
            {
                var next = new Plane(this, vp, size, default, page);
                if (!next.Fits(page, true) || next.Edge39(page, size) < .95f ||
                    Touch26(next.Bounds26(page + 1f, size), hud)) cost += 36f;
            }
            if (Touch26(box, hud)) cost += 60f;
            if (Touch26(box, actor)) cost += 24f;
            if (Touch26(box, new Vector4(.395f, .395f, .605f, .64f))) cost += 8f;
            if (box.X < .235f && box.Y < .177f || box.X < .204f && box.W > .655f ||
                box.Z > .813f && box.W > .685f) cost += 16f;
            if (nearby && old.Z > old.X)
            {
                float dx = box.X + box.Z - old.X - old.Z, dy = box.Y + box.W - old.Y - old.W;
                cost += 9f * (dx * dx + dy * dy);
            }
            else if (Touch26(box, old)) cost += 4f;
            if (cost >= best) continue;
            best = cost;
            spot = point;
            unit = em;
        }
        if (!float.IsFinite(best)) return false;
        Point = spot;
        Right = right * unit;
        Down = down * unit;
        Bow = (Roll39(ref state) - .5f) * .22f;
        return true;
    }
}

// Some themes draw a few particles outside their text bounds. Keep every
// primitive inside the effective viewport, including on letterboxed screens.
internal readonly struct RangeClip39 : IDisposable
{
    private readonly ImDrawListPtr draw;
    private readonly bool enabled;
    internal RangeClip39(ImDrawListPtr draw, bool enabled, Vector2 pos, Vector2 full, Vector2 visible)
    {
        this.draw = draw;
        this.enabled = enabled && visible != full;
        if (!this.enabled) return;
        var corner = pos + (full - visible) * .5f;
        draw.PushClipRect(corner, corner + visible, true);
    }
    public void Dispose()
    {
        if (enabled) draw.PopClipRect();
    }
}
