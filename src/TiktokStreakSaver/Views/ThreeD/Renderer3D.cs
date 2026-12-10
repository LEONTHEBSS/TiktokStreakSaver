namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>
/// Software flat-shaded renderer onto a Microsoft.Maui.Graphics canvas.
/// Pipeline per frame: transform + perspective project, Newell face normals, back-face culling,
/// Blinn-Phong key/fill lighting, Fresnel rim and studio-environment reflections, highlight
/// roll-off, painter's sort (far to near), then one path fill per face.
/// All buffers are reused between frames; the only per-frame allocations are the PathF objects.
/// </summary>
public sealed class Renderer3D
{
    private const int MaxGlints = 3;
    private const float SeamExpand = 0.6f;

    private readonly Dictionary<uint, Color> _colorCache = new();

    private Vec3[] _points = new Vec3[256];
    private float[] _sx = new float[256];
    private float[] _sy = new float[256];
    private int _vertexCount;

    private int[] _indices = new int[1024];
    private int _indexCount;

    private int[] _faceStart = new int[256];
    private int[] _faceCount = new int[256];
    private float[] _faceKey = new float[256];
    private int[] _order = new int[256];
    private Color[] _faceColor = new Color[256];
    private float[] _faceEdge = new float[256];
    private bool[] _faceOpaque = new bool[256];
    private int _faces;

    private readonly float[] _glintX = new float[MaxGlints];
    private readonly float[] _glintY = new float[MaxGlints];
    private readonly float[] _glintPower = new float[MaxGlints];

    private float _centerX;
    private float _centerY;
    private float _pixelsPerUnit;

    /// <summary>Distance from the camera to the origin, in model units. Smaller = stronger perspective.</summary>
    public float CameraDistance { get; set; } = 5f;

    public Lighting3D Lighting { get; } = new();

    /// <summary>Cheaper mode: no translucent back faces, no edge strokes, no glints.</summary>
    public bool Reduced { get; set; }

    /// <summary>Faces drawn in the last frame (diagnostics).</summary>
    public int LastFaceCount { get; private set; }

    /// <summary>Starts a frame. <paramref name="pixelsPerUnit"/> maps one model unit at the origin to screen units.</summary>
    public void Begin(float centerX, float centerY, float pixelsPerUnit)
    {
        _centerX = centerX;
        _centerY = centerY;
        _pixelsPerUnit = pixelsPerUnit;
        _vertexCount = 0;
        _indexCount = 0;
        _faces = 0;
        Array.Clear(_glintPower);
    }

    /// <summary>Projects a view-space point to the screen.</summary>
    public PointF Project(Vec3 p)
    {
        var w = MathF.Max(CameraDistance - p.Z, 0.2f);
        var s = CameraDistance / w * _pixelsPerUnit;
        return new PointF(_centerX + p.X * s, _centerY - p.Y * s);
    }

    /// <summary>Queues a mesh, placed in view space by <paramref name="transform"/> then <paramref name="offset"/>.</summary>
    public void Submit(Mesh3D mesh, Mat3 transform, Vec3 offset, Material3D[] materials)
    {
        if (materials.Length == 0) return;

        var verts = mesh.Vertices;
        EnsureVertices(_vertexCount + verts.Length);
        var vbase = _vertexCount;
        for (int i = 0; i < verts.Length; i++)
        {
            var p = transform.Transform(verts[i]) + offset;
            _points[vbase + i] = p;
            var w = MathF.Max(CameraDistance - p.Z, 0.2f);
            var s = CameraDistance / w * _pixelsPerUnit;
            _sx[vbase + i] = _centerX + p.X * s;
            _sy[vbase + i] = _centerY - p.Y * s;
        }
        _vertexCount += verts.Length;

        var light = Lighting;
        var indices = mesh.Indices;
        for (int f = 0; f < mesh.Faces; f++)
        {
            var start = mesh.FaceStart[f];
            var count = mesh.FaceCount[f];
            var slot = mesh.FaceSlot[f];
            var mat = materials[slot < materials.Length ? slot : materials.Length - 1];

            // Newell normal and centroid in view space.
            float nx = 0, ny = 0, nz = 0, cx = 0, cy = 0, cz = 0;
            for (int k = 0; k < count; k++)
            {
                var a = _points[vbase + indices[start + k]];
                var b = _points[vbase + indices[start + (k + 1 == count ? 0 : k + 1)]];
                nx += (a.Y - b.Y) * (a.Z + b.Z);
                ny += (a.Z - b.Z) * (a.X + b.X);
                nz += (a.X - b.X) * (a.Y + b.Y);
                cx += a.X;
                cy += a.Y;
                cz += a.Z;
            }
            var inv = 1f / count;
            var center = new Vec3(cx * inv, cy * inv, cz * inv);
            var n = new Vec3(nx, ny, nz).Normalized();
            var v = new Vec3(-center.X, -center.Y, CameraDistance - center.Z).Normalized();
            var ndv = Vec3.Dot(n, v);

            var back = ndv < 0f;
            if (back)
            {
                if (!mat.DoubleSided || Reduced) continue;
                n = -n;
                ndv = -ndv;
            }

            // Lighting.
            var albedo = Vec3.Lerp(mat.ColorA, mat.ColorB, mesh.FaceTag[f]);
            var kd = mat.Diffuse * (1f - mat.Metallic * 0.8f);
            var d1 = MathF.Max(Vec3.Dot(n, light.KeyDir), 0f);
            var d2 = MathF.Max(Vec3.Dot(n, light.FillDir), 0f);
            var col = albedo * (light.AmbientColor * mat.Ambient + light.KeyColor * (d1 * kd) + light.FillColor * (d2 * kd));

            var h1 = (light.KeyDir + v).Normalized();
            var h2 = (light.FillDir + v).Normalized();
            var s1 = MathF.Pow(MathF.Max(Vec3.Dot(n, h1), 0f), mat.Shininess);
            var s2 = MathF.Pow(MathF.Max(Vec3.Dot(n, h2), 0f), mat.Shininess * 0.7f);
            var specTint = Vec3.Lerp(Vec3.One, albedo, mat.Metallic);
            col += (light.KeyColor * s1 + light.FillColor * (s2 * 0.8f)) * specTint * mat.Specular;

            var g = 1f - ndv;
            var g2 = g * g;
            var fresnel3 = g2 * g;
            var schlick = 0.04f + 0.96f * g2 * g2 * g;
            var r = n * (2f * ndv) - v;
            var reflectAmount = mat.Reflect * (mat.Metallic + (1f - mat.Metallic) * schlick * 2.2f);
            col += light.Environment(r) * Vec3.Lerp(Vec3.One, albedo, mat.Metallic) * reflectAmount;
            col += light.RimColor * (fresnel3 * mat.Rim);
            col += albedo * mat.Emissive;
            if (back) col *= mat.BackfaceDim;

            var alpha = Math3D.Clamp01(mat.Alpha + (1f - mat.Alpha) * fresnel3 * mat.FresnelAlpha);
            if (back) alpha *= 0.85f;

            // Store the face.
            EnsureFaces(_faces + 1);
            EnsureIndices(_indexCount + count);
            _faceStart[_faces] = _indexCount;
            _faceCount[_faces] = count;
            for (int k = 0; k < count; k++)
                _indices[_indexCount++] = vbase + indices[start + k];
            _faceKey[_faces] = center.Z + mesh.FaceBias[f];
            _order[_faces] = _faces;
            _faceColor[_faces] = ToColor(col, alpha);
            _faceOpaque[_faces] = alpha >= 0.99f;
            _faceEdge[_faces] = !back && !Reduced && mat.EdgeGlow > 0f
                ? Math3D.Clamp01(mat.EdgeGlow * (0.35f + 0.65f * MathF.Max(d1, s1)))
                : 0f;
            _faces++;

            if (!back && !Reduced && mat.Glint > 0f)
            {
                var power = s1 * mat.Glint;
                if (power > 0.45f)
                {
                    var sx = 0f;
                    var sy = 0f;
                    for (int k = 0; k < count; k++)
                    {
                        var idx = vbase + indices[start + k];
                        sx += _sx[idx];
                        sy += _sy[idx];
                    }
                    OfferGlint(sx * inv, sy * inv, power);
                }
            }
        }
    }

    /// <summary>Sorts and paints everything queued since <see cref="Begin"/>.</summary>
    public void Render(ICanvas canvas)
    {
        LastFaceCount = _faces;
        if (_faces == 0) return;

        Array.Sort(_faceKey, _order, 0, _faces);
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeSize = 0.8f;

        for (int i = 0; i < _faces; i++)
        {
            var f = _order[i];
            var start = _faceStart[f];
            var count = _faceCount[f];

            float mx = 0, my = 0;
            for (int k = 0; k < count; k++)
            {
                mx += _sx[_indices[start + k]];
                my += _sy[_indices[start + k]];
            }
            mx /= count;
            my /= count;

            // Opaque faces grow by a fraction of a pixel to hide anti-aliasing seams between neighbours.
            var expand = _faceOpaque[f] ? SeamExpand : 0f;
            var path = new PathF();
            for (int k = 0; k < count; k++)
            {
                var idx = _indices[start + k];
                var x = _sx[idx];
                var y = _sy[idx];
                if (expand > 0f)
                {
                    var dx = x - mx;
                    var dy = y - my;
                    var d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 0.01f)
                    {
                        x += dx / d * expand;
                        y += dy / d * expand;
                    }
                }
                if (k == 0) path.MoveTo(x, y);
                else path.LineTo(x, y);
            }
            path.Close();

            canvas.FillColor = _faceColor[f];
            canvas.FillPath(path);

            var edge = _faceEdge[f];
            if (edge > 0.02f)
            {
                canvas.StrokeColor = ToColor(new Vec3(1f, 1f, 1f), edge);
                canvas.DrawPath(path);
            }
        }

        DrawGlints(canvas);
    }

    private void DrawGlints(ICanvas canvas)
    {
        var scale = Math.Clamp(_pixelsPerUnit / 110f, 0.6f, 1.6f);
        for (int i = 0; i < MaxGlints; i++)
        {
            var p = _glintPower[i];
            if (p <= 0f) continue;
            var x = _glintX[i];
            var y = _glintY[i];
            var size = (5f + 11f * Math.Min(p, 1.2f)) * scale;
            var alpha = Math3D.Clamp01(0.35f + p * 0.5f);

            canvas.StrokeSize = 1.1f;
            canvas.StrokeColor = ToColor(new Vec3(1f, 1f, 1f), alpha);
            canvas.DrawLine(x - size, y, x + size, y);
            canvas.DrawLine(x, y - size, x, y + size);
            var d = size * 0.35f;
            canvas.StrokeColor = ToColor(new Vec3(1f, 1f, 1f), alpha * 0.5f);
            canvas.DrawLine(x - d, y - d, x + d, y + d);
            canvas.DrawLine(x - d, y + d, x + d, y - d);
            canvas.FillColor = ToColor(new Vec3(1f, 1f, 1f), alpha);
            canvas.FillCircle(x, y, 1.6f * scale);
        }
    }

    private void OfferGlint(float x, float y, float power)
    {
        var weakest = 0;
        for (int i = 1; i < MaxGlints; i++)
        {
            if (_glintPower[i] < _glintPower[weakest]) weakest = i;
        }
        if (power <= _glintPower[weakest]) return;
        _glintX[weakest] = x;
        _glintY[weakest] = y;
        _glintPower[weakest] = power;
    }

    /// <summary>
    /// Highlight roll-off: channels above 1 bleed into the others (hot highlights go white instead of
    /// clipping to a flat hue), then a soft shoulder keeps saturated midtones untouched.
    /// Colors are cached by their 8-bit value so repeated shades do not allocate.
    /// </summary>
    internal Color ToColor(Vec3 c, float alpha)
    {
        float r = MathF.Max(c.X, 0f), g = MathF.Max(c.Y, 0f), b = MathF.Max(c.Z, 0f);
        var peak = MathF.Max(r, MathF.Max(g, b));
        if (peak > 1f)
        {
            var bleed = (peak - 1f) * 0.45f;
            r += bleed;
            g += bleed;
            b += bleed;
        }

        uint R = (uint)(Shoulder(r) * 255f + 0.5f);
        uint G = (uint)(Shoulder(g) * 255f + 0.5f);
        uint B = (uint)(Shoulder(b) * 255f + 0.5f);
        uint A = (uint)(Math3D.Clamp01(alpha) * 255f + 0.5f);
        var key = (A << 24) | (R << 16) | (G << 8) | B;

        if (_colorCache.TryGetValue(key, out var cached)) return cached;
        if (_colorCache.Count > 6000) _colorCache.Clear();
        var color = new Color(R / 255f, G / 255f, B / 255f, A / 255f);
        _colorCache[key] = color;
        return color;
    }

    private static float Shoulder(float x)
    {
        const float knee = 0.8f;
        if (x <= knee) return x;
        return knee + (1f - knee) * (1f - MathF.Exp(-(x - knee) * 5f));
    }

    private void EnsureVertices(int needed)
    {
        if (needed <= _points.Length) return;
        var size = Math.Max(needed, _points.Length * 2);
        Array.Resize(ref _points, size);
        Array.Resize(ref _sx, size);
        Array.Resize(ref _sy, size);
    }

    private void EnsureIndices(int needed)
    {
        if (needed <= _indices.Length) return;
        Array.Resize(ref _indices, Math.Max(needed, _indices.Length * 2));
    }

    private void EnsureFaces(int needed)
    {
        if (needed <= _faceStart.Length) return;
        var size = Math.Max(needed, _faceStart.Length * 2);
        Array.Resize(ref _faceStart, size);
        Array.Resize(ref _faceCount, size);
        Array.Resize(ref _faceKey, size);
        Array.Resize(ref _order, size);
        Array.Resize(ref _faceColor, size);
        Array.Resize(ref _faceEdge, size);
        Array.Resize(ref _faceOpaque, size);
    }
}
