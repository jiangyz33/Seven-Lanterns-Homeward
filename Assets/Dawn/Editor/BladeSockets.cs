using System;
using UnityEngine;

// All distances are in metres in Blade.hand space. The hand owns the draw
// animation, handedness and avatar scale. None of those are baked into a tip.
public static class BladeSockets
{
    const int Count = 31;
    const float Tolerance = .0001f;

    internal static int Family(int slot)
    {
        if (slot < 0 || slot >= Count) throw new ArgumentOutOfRangeException(nameof(slot));
        return slot < 7 ? slot : slot < 28 ? (slot - 7) / 3 : (slot - 28) * 2;
    }

    // Direction is independent of the offset. In particular, the lantern
    // hangs below the wrist and the two curved blades end off the shaft axis.
    public static Vector3 Axis(int slot)
    {
        int w = Family(slot);
        return w == 1 || w == 4 || w == 6 ? Vector3.forward : Vector3.up;
    }

    static Vector3 Y(float y) => new Vector3(0, y, 0);

    // Authored landmarks from Steel, Tool, Reward* and FocusShape. Keep the
    // order of the runtime banks, including the three separate starter meshes.
    static readonly Vector3[] Landmarks = {
        Y(.968f), Y(.180f), Y(.852f), Y(.674f), Arrow, Y(1.392f), Y(-.262f),
        new Vector3(.081f, 1.022f, 0), Y(.978f), Y(.962f),
        Y(.180f), Y(.180f), Y(.180f),
        Y(.992f), Y(.823f), Y(.810f),
        Y(.674f), Y(.674f), Y(.674f),
        Arrow, Arrow, Arrow,
        Y(1.420f), Y(1.410f), new Vector3(-.053f, 1.396f, 0),
        Y(-.259f), Y(-.259f), Y(-.259f),
        Y(.819f), Y(.852f), Arrow
    };

    // Blade.WindupShape at full draw. The arrow mesh starts at the nock
    // and its last 1 mm radius cap is .825 m down local +Z.
    static Vector3 Arrow => new Vector3(-.052f, .040f, -.207f - .196f + .825f);

    public static void Bake(Blade b)
    {
        if (!b) throw new ArgumentNullException(nameof(b));
        b.tips = (Vector3[])Landmarks.Clone();
        Check(b);
    }

    static GameObject Model(Blade b, int slot)
    {
        if (slot < 7) return b.kit[slot];
        if (slot < 28) return b.styles[slot - 7];
        return slot == 28 ? b.shortSword : slot == 29 ? b.starterStaff : b.starterBow;
    }

    static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Blade socket: " + detail);
    }

    static bool Near(Vector3 a, Vector3 b, float tolerance = Tolerance)
    {
        return (a - b).sqrMagnitude <= tolerance * tolerance;
    }

    static Vector3 Vertex(Vector3[] vertices, Vector3 at, string label, float tolerance = Tolerance)
    {
        foreach (var p in vertices)
            if (Near(p, at, tolerance)) return p;
        throw new InvalidOperationException("Missing socket landmark on " + label + " at " + at.ToString("F4"));
    }

    static void Pair(Vector3[] vertices, Vector3 center, Vector3 arm, string label, float tolerance = Tolerance)
    {
        Vertex(vertices, center + arm, label, tolerance);
        Vertex(vertices, center - arm, label, tolerance);
    }

    // Read-only. Check actual sharedMesh vertices, even for inactive models.
    // Whole-mesh bounds would put a staff shot on its halo, a hammer hit on
    // its finial and a lantern shot on the carrying handle.
    public static void Check(Blade b)
    {
        Require(b && b.hand && b.tips != null && b.tips.Length == Count, "expected 31 hand offsets");
        Require(b.kit != null && b.kit.Length == 7 && b.kit[0] == b.sprout &&
            b.styles != null && b.styles.Length == 21, "incomplete weapon bank");
        Require(b.forms != null && b.forms.Length > 4 && b.forms[4] &&
            b.bloom && b.bloom.transform.parent == b.hand, "missing nocked arrow");
        var arrow = b.forms[4].vertices;
        Vertex(arrow, Vector3.zero, "arrow nock");
        var arrowHead = Vertex(arrow, Vector3.forward * .825f, "arrow head");
        foreach (var p in arrow) Require(p.z <= arrowHead.z + Tolerance, "arrow extends beyond point");

        for (int i = 0; i < Count; i++)
        {
            var model = Model(b, i);
            Require(model, "missing model " + i);
            var t = model.transform;
            string label = i + " " + model.name;
            Require(t.parent == b.hand && Near(t.localPosition, Vector3.zero) &&
                Near(t.localScale, Vector3.one) && Quaternion.Angle(t.localRotation, Quaternion.identity) < .01f,
                "grip or axis changed on " + label);
            var filter = model.GetComponent<MeshFilter>();
            Require(filter && filter.sharedMesh && filter.sharedMesh.vertexCount > 0, "missing mesh on " + label);
            var vertices = filter.sharedMesh.vertices;
            var tip = b.tips[i];
            Require(Near(tip, Landmarks[i]), "offset mismatch on " + label);
            switch (Family(i))
            {
                case 0:
                case 5:
                    Vertex(vertices, tip, label);
                    foreach (var p in vertices) Require(p.y <= tip.y + Tolerance, label);
                    break;
                case 1:
                    // Opposite ends of the main ring, excluding hooks and medals.
                    float radius = i == 1 ? .210f : .182f;
                    Pair(vertices, tip, Vector3.right * radius, label);
                    Pair(vertices, tip, Vector3.up * radius, label);
                    break;
                case 2:
                    // Crystal poles or the middle tine and shaft cap of the trident.
                    Vertex(vertices, tip, label);
                    Vertex(vertices, Y(i == 13 ? .535f : i == 14 ? .599f : i == 15 ? .612f : .586f), label);
                    break;
                case 3:
                    // Opposite corners of the block, or the two axle ends.
                    Vector3 half = i == 16 ? new Vector3(.268f, .119f, .114f) :
                        Vector3.right * (i == 3 ? .245f : i == 17 ? .256f : .230f);
                    Pair(vertices, tip, half, label);
                    break;
                case 4:
                    // The bowstrings meet the limbs inside their end jewels.
                    // The recurve jewel has no centre vertex (6.84 mm to its nearest pole).
                    Pair(vertices, new Vector3(-.052f, 0, -.207f), Y(.615f), label, .007f);
                    Require(Near(tip, new Vector3(-.052f, .040f, -.403f) + arrowHead), label);
                    break;
                case 6:
                    // Midpoint between the two caps of the glowing vessel.
                    Pair(vertices, tip, Y(i == 6 ? .119f : .112f), label);
                    break;
            }
        }
        Debug.Log("[BladeSockets] PASS 7 weapons, 21 variants, 3 starters and full-draw arrow");
    }

}
