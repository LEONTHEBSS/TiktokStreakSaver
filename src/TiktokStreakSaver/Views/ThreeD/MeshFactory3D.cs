namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>
/// Procedural meshes for the 3D views. Built once and cached by the views (static), so
/// nothing here runs per frame. Face counts are deliberately modest: every visible face
/// is one native path fill, and the budget is ~300 per frame for 30 fps on mid-range phones.
/// </summary>
public static class MeshFactory3D
{
    private const float Tau = MathF.PI * 2f;

    /// <summary>
    /// Faceted flame: alternating-offset rings form diamond facets, twisting and leaning upward to a sharp tip.
    /// Face tag = normalized height (0 at the base, 1 at the tip). Height spans -h/2..h/2 on Y.
    /// </summary>
    public static Mesh3D CrystalFlame(int sides, int rings, float height, float radius, float twist, float lean, int seed, int slot = 0)
    {
        var b = new MeshBuilder3D();
        var half = height * 0.5f;
        var ringStart = new int[rings];
        var ringT = new float[rings];

        float AxisX(float t) => lean * MathF.Sin(t * MathF.PI * 0.85f) * t;

        // Bottom apex sits a little above the lowest ring point for a rounded base.
        var bottom = b.Vertex(AxisX(0f), -half, 0f);
        for (int k = 0; k < rings; k++)
        {
            var t = (k + 1f) / (rings + 1f);
            ringT[k] = t;
            var shaped = MathF.Pow(t, 0.62f);
            var r = radius * MathF.Pow(MathF.Sin(MathF.PI * shaped), 1.15f) * (1f - 0.25f * t);
            var y = -half + height * t;
            var offset = (k % 2 == 0 ? 0f : 0.5f) * Tau / sides;
            ringStart[k] = b.VertexCount;
            for (int j = 0; j < sides; j++)
            {
                var n = seed * 131 + k * 17 + j;
                var a = Tau * j / sides + offset + twist * t + Math3D.Hash(n) * 0.18f;
                var rr = r * (1f + Math3D.Hash(n + 7) * 0.12f);
                var yy = y + Math3D.Hash(n + 13) * height * 0.018f;
                b.Vertex(AxisX(t) + MathF.Cos(a) * rr, yy, MathF.Sin(a) * rr);
            }
        }
        var top = b.Vertex(AxisX(1f) + lean * 0.12f, half, 0f);

        Vec3 Out(int[] f, float t)
        {
            var c = b.Center(f);
            return c - new Vec3(AxisX(t), c.Y, 0f);
        }

        // Base fan (points mostly down).
        for (int j = 0; j < sides; j++)
        {
            var f = new[] { bottom, ringStart[0] + j, ringStart[0] + (j + 1) % sides };
            b.Face(Out(f, ringT[0] * 0.5f) + new Vec3(0f, -0.5f, 0f), ringT[0] * 0.5f, slot, f);
        }

        // Diamond strips between rings. Odd rings are rotated half a step, so each upper vertex sits
        // between two lower ones (or vice versa) and the strip triangulates into kite facets.
        for (int k = 0; k < rings - 1; k++)
        {
            int lo = ringStart[k], hi = ringStart[k + 1];
            var t = (ringT[k] + ringT[k + 1]) * 0.5f;
            bool shifted = k % 2 == 0; // the upper ring is the half-step one
            for (int j = 0; j < sides; j++)
            {
                int l0 = lo + j, l1 = lo + (j + 1) % sides;
                int h0 = hi + j, h1 = hi + (j + 1) % sides;
                int[] f1, f2;
                if (shifted)
                {
                    // h0 lies between l0 and l1.
                    f1 = new[] { l0, l1, h0 };
                    f2 = new[] { h0, l1, h1 };
                }
                else
                {
                    // l0 lies between h0 and h1, and h1 between l0 and l1.
                    f1 = new[] { h0, h1, l0 };
                    f2 = new[] { l0, l1, h1 };
                }
                b.Face(Out(f1, t), t, slot, f1);
                b.Face(Out(f2, t), t, slot, f2);
            }
        }

        // Tip fan.
        var last = ringStart[rings - 1];
        var tipT = (ringT[rings - 1] + 1f) * 0.5f;
        for (int j = 0; j < sides; j++)
        {
            var f = new[] { last + j, last + (j + 1) % sides, top };
            b.Face(Out(f, tipT), tipT, slot, f);
        }

        return b.Build();
    }

    /// <summary>
    /// Torus around the Y axis with an elliptical, faceted cross-section (radial half-width <paramref name="tubeRadial"/>,
    /// axial half-height <paramref name="tubeAxial"/>). Face tag = angle around the ring (0..1).
    /// </summary>
    public static Mesh3D Torus(float major, float tubeRadial, float tubeAxial, int segments, int sides, int slot = 0, float sideTwist = 0.5f)
    {
        var b = new MeshBuilder3D();
        for (int i = 0; i < segments; i++)
        {
            var u = Tau * i / segments;
            float cu = MathF.Cos(u), su = MathF.Sin(u);
            for (int j = 0; j < sides; j++)
            {
                var v = Tau * (j + sideTwist) / sides;
                var r = major + MathF.Cos(v) * tubeRadial;
                b.Vertex(cu * r, MathF.Sin(v) * tubeAxial, su * r);
            }
        }

        for (int i = 0; i < segments; i++)
        {
            var i1 = (i + 1) % segments;
            var um = Tau * (i + 0.5f) / segments;
            var tube = new Vec3(MathF.Cos(um) * major, 0f, MathF.Sin(um) * major);
            for (int j = 0; j < sides; j++)
            {
                var j1 = (j + 1) % sides;
                var f = new[] { i * sides + j, i1 * sides + j, i1 * sides + j1, i * sides + j1 };
                b.Face(b.Center(f) - tube, (float)i / segments, slot, f);
            }
        }
        return b.Build();
    }

    /// <summary>Round brilliant-style gem centered on the origin, table facing +Y. Tag = 0 crown .. 1 pavilion.</summary>
    public static Mesh3D Gem(float radius, int sides, int slot = 0)
    {
        var b = new MeshBuilder3D();
        var half = Tau / sides * 0.5f;
        int table = b.VertexCount;
        for (int j = 0; j < sides; j++)
        {
            var a = Tau * j / sides;
            b.Vertex(MathF.Cos(a) * radius * 0.56f, radius * 0.42f, MathF.Sin(a) * radius * 0.56f);
        }
        int girdleTop = b.VertexCount;
        for (int j = 0; j < sides; j++)
        {
            var a = Tau * j / sides + half;
            b.Vertex(MathF.Cos(a) * radius, radius * 0.06f, MathF.Sin(a) * radius);
        }
        int girdleBottom = b.VertexCount;
        for (int j = 0; j < sides; j++)
        {
            var a = Tau * j / sides + half;
            b.Vertex(MathF.Cos(a) * radius, -radius * 0.04f, MathF.Sin(a) * radius);
        }
        int pavilion = b.VertexCount;
        for (int j = 0; j < sides; j++)
        {
            var a = Tau * j / sides;
            b.Vertex(MathF.Cos(a) * radius * 0.52f, -radius * 0.5f, MathF.Sin(a) * radius * 0.52f);
        }
        int culet = b.Vertex(0f, -radius * 0.95f, 0f);

        var tableFace = new int[sides];
        for (int j = 0; j < sides; j++) tableFace[j] = table + j;
        b.Face(new Vec3(0, 1, 0), 0f, slot, tableFace);

        for (int j = 0; j < sides; j++)
        {
            int jn = (j + 1) % sides, jp = (j + sides - 1) % sides;
            Add(b, slot, 0.2f, table + j, table + jn, girdleTop + j);
            Add(b, slot, 0.3f, girdleTop + jp, table + j, girdleTop + j);
            Add(b, slot, 0.5f, girdleTop + j, girdleTop + jn, girdleBottom + jn, girdleBottom + j);
            Add(b, slot, 0.7f, girdleBottom + jp, girdleBottom + j, pavilion + j);
            Add(b, slot, 0.8f, pavilion + j, girdleBottom + j, pavilion + jn);
            Add(b, slot, 1f, pavilion + j, pavilion + jn, culet);
        }
        return b.Build();
    }

    /// <summary>Low-poly icosahedron bead (20 faces).</summary>
    public static Mesh3D Icosahedron(float radius, int slot = 0)
    {
        const float phi = 1.618034f;
        var b = new MeshBuilder3D();
        var s = radius / MathF.Sqrt(1f + phi * phi);
        foreach (var a in new[] { -1f, 1f })
        foreach (var c in new[] { -phi, phi })
        {
            b.Vertex(0, a * s, c * s);
            b.Vertex(a * s, c * s, 0);
            b.Vertex(c * s, 0, a * s);
        }
        var edge2 = 4f * s * s + 0.001f * radius * radius;
        for (int i = 0; i < 12; i++)
        for (int j = i + 1; j < 12; j++)
        for (int k = j + 1; k < 12; k++)
        {
            if (Dist2(b[i], b[j]) < edge2 * 1.01f && Dist2(b[j], b[k]) < edge2 * 1.01f && Dist2(b[i], b[k]) < edge2 * 1.01f)
                Add(b, slot, (b[i].Y + b[j].Y + b[k].Y) / (6f * radius) + 0.5f, i, j, k);
        }
        return b.Build();
    }

    /// <summary>
    /// Medal facing +Z: raised beveled rim (slot 0, metal), recessed enamel field (slot 1),
    /// faceted five-point star in relief (slot 2) and a hanging loop (slot 0). Radius 1.
    /// </summary>
    public static Mesh3D Medal(int segments = 40)
    {
        var b = new MeshBuilder3D();
        // Profile from the field edge, over the rim, round the side to the back face: (radius, z).
        (float R, float Z)[] profile =
        {
            (0.80f, 0.040f),
            (0.83f, 0.085f),
            (0.93f, 0.085f),
            (1.00f, 0.040f),
            (1.00f, -0.040f),
            (0.93f, -0.080f),
        };

        var rings = new int[profile.Length];
        for (int p = 0; p < profile.Length; p++)
        {
            rings[p] = b.VertexCount;
            for (int i = 0; i < segments; i++)
            {
                var a = Tau * i / segments;
                b.Vertex(MathF.Cos(a) * profile[p].R, MathF.Sin(a) * profile[p].R, profile[p].Z);
            }
        }

        for (int p = 0; p < profile.Length - 1; p++)
        {
            var dr = profile[p + 1].R - profile[p].R;
            var dz = profile[p + 1].Z - profile[p].Z;
            // Outward 2D normal of the profile segment, in (radial, z).
            float nr = -dz, nz = dr;
            var tag = (float)p / (profile.Length - 1);
            for (int i = 0; i < segments; i++)
            {
                var i1 = (i + 1) % segments;
                var am = Tau * (i + 0.5f) / segments;
                var outward = new Vec3(MathF.Cos(am) * nr, MathF.Sin(am) * nr, nz);
                b.Face(outward, tag, 0, 0.05f, rings[p] + i, rings[p] + i1, rings[p + 1] + i1, rings[p + 1] + i);
            }
        }

        // Recessed enamel field, pushed back in the sort so rim and star always paint over it.
        var field = new int[segments];
        for (int i = 0; i < segments; i++) field[i] = rings[0] + i;
        b.Face(new Vec3(0, 0, 1), 0.5f, 1, -0.6f, field);

        var back = new int[segments];
        for (int i = 0; i < segments; i++) back[i] = rings[^1] + i;
        b.Face(new Vec3(0, 0, -1), 1f, 0, -0.2f, back);

        // Faceted star: each arm is split along its ridge into two triangles that catch light differently.
        const int points = 5;
        var apex = b.Vertex(0f, 0f, 0.20f);
        var outline = new int[points * 2];
        for (int i = 0; i < points * 2; i++)
        {
            var a = MathF.PI / 2f + MathF.PI * i / points;
            var r = i % 2 == 0 ? 0.62f : 0.26f;
            outline[i] = b.Vertex(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.042f);
        }
        for (int i = 0; i < points * 2; i++)
        {
            var f = new[] { apex, outline[i], outline[(i + 1) % (points * 2)] };
            var c = b.Center(f);
            b.Face(new Vec3(c.X, c.Y, 0.35f), i % 2 == 0 ? 0f : 1f, 2, 0.35f, f);
        }

        // Hanging loop in the medal plane, overlapping the rim so it reads as attached.
        var loop = Torus(0.13f, 0.035f, 0.035f, 18, 5, 0);
        b.Append(loop, Mat3.RotationX(MathF.PI / 2f), new Vec3(0f, 1.09f, 0f));
        return b.Build();
    }

    /// <summary>Chamfered hexagonal plinth, top face at y = 0. Tag 0 top .. 1 bottom.</summary>
    public static Mesh3D Plinth(float radius, float height, int sides = 6, int slot = 0)
    {
        var b = new MeshBuilder3D();
        var chamfer = height * 0.22f;
        (float R, float Y)[] profile =
        {
            (radius - chamfer, 0f),
            (radius, -chamfer),
            (radius, -height),
        };
        var rings = new int[profile.Length];
        for (int p = 0; p < profile.Length; p++)
        {
            rings[p] = b.VertexCount;
            for (int i = 0; i < sides; i++)
            {
                var a = Tau * (i + 0.5f) / sides;
                b.Vertex(MathF.Cos(a) * profile[p].R, profile[p].Y, MathF.Sin(a) * profile[p].R);
            }
        }

        var top = new int[sides];
        for (int i = 0; i < sides; i++) top[i] = rings[0] + i;
        b.Face(new Vec3(0, 1, 0), 0f, slot, -0.3f, top);

        for (int p = 0; p < profile.Length - 1; p++)
        {
            for (int i = 0; i < sides; i++)
            {
                var i1 = (i + 1) % sides;
                var f = new[] { rings[p] + i, rings[p] + i1, rings[p + 1] + i1, rings[p + 1] + i };
                var c = b.Center(f);
                b.Face(new Vec3(c.X, p == 0 ? radius : 0f, c.Z), 0.3f + p * 0.5f, slot, f);
            }
        }

        var bottom = new int[sides];
        for (int i = 0; i < sides; i++) bottom[i] = rings[^1] + i;
        b.Face(new Vec3(0, -1, 0), 1f, slot, bottom);
        return b.Build();
    }

    private static void Add(MeshBuilder3D b, int slot, float tag, params int[] f) =>
        b.Face(b.Center(f), tag, slot, f);

    private static float Dist2(Vec3 a, Vec3 b)
    {
        var d = a - b;
        return Vec3.Dot(d, d);
    }
}
