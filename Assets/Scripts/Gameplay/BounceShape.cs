using System;
using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>
    /// A solid the ball bounces off, read live from a UI RectTransform so moving / scaled / rotated objects just work.
    /// Box: the (rotated) rect. Capsule: a pill along the rect's x axis whose radius is half the rect height
    /// (a square rect gives a circle). Geometry is returned in PlayArea local units.
    /// </summary>
    public class BounceShape
    {
        public enum Kind { Box, Capsule }

        public Kind kind;
        public RectTransform rect;
        public bool solid = true;
        public SoundManager.SfxType sfx = SoundManager.SfxType.WallTap;
        public Action onHit;

        public BounceShape(Kind kind, RectTransform rect, SoundManager.SfxType sfx, Action onHit = null)
        {
            this.kind = kind; this.rect = rect; this.sfx = sfx; this.onHit = onHit;
        }

        public bool Active => solid && rect != null && rect.gameObject.activeInHierarchy;

        /// <summary>Contact between a circle (centre p, radius r, PlayArea space) and this shape.</summary>
        public bool Contact(RectTransform space, Vector2 p, float r, out Vector2 normal, out float depth)
        {
            normal = Vector2.up; depth = 0f;
            Vector2 c = space.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            float sx = rect.lossyScale.x / Mathf.Max(1e-5f, space.lossyScale.x);
            float sy = rect.lossyScale.y / Mathf.Max(1e-5f, space.lossyScale.y);
            Vector2 half = new Vector2(rect.rect.width * 0.5f * Mathf.Abs(sx), rect.rect.height * 0.5f * Mathf.Abs(sy));
            if (half.x <= 0f || half.y <= 0f) return false;
            float angle = (rect.eulerAngles.z - space.eulerAngles.z) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector2 d = p - c;
            Vector2 local = new Vector2(d.x * cos + d.y * sin, -d.x * sin + d.y * cos);

            Vector2 nLocal;
            if (kind == Kind.Box)
            {
                Vector2 q = new Vector2(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y));
                Vector2 diff = local - q;
                float dist = diff.magnitude;
                if (dist > 1e-4f)
                {
                    if (dist >= r) return false;
                    nLocal = diff / dist;
                    depth = r - dist;
                }
                else
                {
                    // Centre inside the box: push out through the nearest face.
                    float px = half.x - Mathf.Abs(local.x), py = half.y - Mathf.Abs(local.y);
                    if (px < py) { nLocal = new Vector2(Mathf.Sign(local.x == 0 ? 1 : local.x), 0f); depth = px + r; }
                    else { nLocal = new Vector2(0f, Mathf.Sign(local.y == 0 ? 1 : local.y)); depth = py + r; }
                }
            }
            else
            {
                float radius = Mathf.Min(half.x, half.y);
                float seg = Mathf.Max(0f, half.x - radius);
                Vector2 q = new Vector2(Mathf.Clamp(local.x, -seg, seg), 0f);
                Vector2 diff = local - q;
                float dist = diff.magnitude;
                if (dist >= r + radius) return false;
                nLocal = dist > 1e-4f ? diff / dist : Vector2.up;
                depth = r + radius - dist;
            }
            normal = new Vector2(nLocal.x * cos - nLocal.y * sin, nLocal.x * sin + nLocal.y * cos);
            return true;
        }
    }
}
