namespace TiktokStreakSaver.Views.Backgrounds;

/// <summary>Tumbling wireframe icosahedron with a counter-rotating core, drawn in perspective.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class WireframeView : AnimatedBackground
{
    private const float Phi = 1.618034f;
    private const float Norm = 0.525731f; // 1 / sqrt(1 + Phi^2)

    private static readonly (float X, float Y, float Z)[] Vertices = BuildVertices();
    private static readonly (int A, int B)[] Edges = BuildEdges();

    private readonly PointF[] _points = new PointF[12];
    private readonly float[] _depth = new float[12];
    private Color[] _outer = Array.Empty<Color>();
    private Color[] _inner = Array.Empty<Color>();

    /// <summary>Shape center as a fraction of the view width.</summary>
    public float CenterX { get; set; } = 0.5f;

    /// <summary>Shape center as a fraction of the view height.</summary>
    public float CenterY { get; set; } = 0.4f;

    /// <summary>Radius as a fraction of the shorter side.</summary>
    public float SizeRatio { get; set; } = 0.36f;

    protected override void OnColorsChanged()
    {
        _outer = Ramp(Accent, 0.9f);
        _inner = Ramp(Primary, 0.9f);
    }

    protected override void Render(ICanvas canvas, float width, float height)
    {
        var cx = width * CenterX;
        var cy = height * CenterY;
        var radius = Math.Min(width, height) * SizeRatio;

        DrawShape(canvas, cx, cy, radius, Time * 0.35f, Time * 0.5f, _outer);
        DrawShape(canvas, cx, cy, radius * 0.48f, -Time * 0.8f, -Time * 0.6f, _inner);
    }

    private void DrawShape(ICanvas canvas, float cx, float cy, float radius, float angleX, float angleY, Color[] ramp)
    {
        float cosX = MathF.Cos(angleX), sinX = MathF.Sin(angleX);
        float cosY = MathF.Cos(angleY), sinY = MathF.Sin(angleY);

        for (int i = 0; i < Vertices.Length; i++)
        {
            var (x, y, z) = Vertices[i];
            var x1 = x * cosY + z * sinY;
            var z1 = z * cosY - x * sinY;
            var y1 = y * cosX - z1 * sinX;
            var z2 = y * sinX + z1 * cosX;
            var perspective = 3f / (3f + z2);
            _points[i] = new PointF(cx + x1 * radius * perspective, cy + y1 * radius * perspective);
            _depth[i] = (1f - z2) / 2f; // 0 = far, 1 = near
        }

        foreach (var (a, b) in Edges)
        {
            var near = (_depth[a] + _depth[b]) / 2f;
            canvas.StrokeSize = 0.6f + near * 2f;
            canvas.StrokeColor = ramp[Shade(0.1f + near * near)];
            canvas.DrawLine(_points[a].X, _points[a].Y, _points[b].X, _points[b].Y);
        }

        for (int i = 0; i < Vertices.Length; i++)
        {
            canvas.FillColor = ramp[1];
            canvas.FillCircle(_points[i].X, _points[i].Y, 3f + _depth[i] * 6f);
            canvas.FillColor = ramp[Shade(0.2f + _depth[i])];
            canvas.FillCircle(_points[i].X, _points[i].Y, 1f + _depth[i] * 2f);
        }
    }

    private static (float, float, float)[] BuildVertices()
    {
        var list = new List<(float, float, float)>(12);
        foreach (var a in new[] { -Norm, Norm })
        {
            foreach (var b in new[] { -Phi * Norm, Phi * Norm })
            {
                list.Add((0, a, b));
                list.Add((a, b, 0));
                list.Add((b, 0, a));
            }
        }
        return list.ToArray();
    }

    private static (int, int)[] BuildEdges()
    {
        // On the unit icosahedron neighbours are 2 * Norm apart.
        var edges = new List<(int, int)>(30);
        for (int a = 0; a < Vertices.Length; a++)
        {
            for (int b = a + 1; b < Vertices.Length; b++)
            {
                var dx = Vertices[a].X - Vertices[b].X;
                var dy = Vertices[a].Y - Vertices[b].Y;
                var dz = Vertices[a].Z - Vertices[b].Z;
                if (dx * dx + dy * dy + dz * dz < 4f * Norm * Norm + 0.1f)
                    edges.Add((a, b));
            }
        }
        return edges.ToArray();
    }
}
