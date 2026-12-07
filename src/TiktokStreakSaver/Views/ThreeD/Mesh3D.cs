namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>
/// Polygon mesh: shared vertices plus convex faces (3+ indices each). Every face carries a
/// gradient tag (0..1), a material slot and a depth bias for the painter's sort.
/// Topology is immutable; <see cref="Vertices"/> may be rewritten per frame for deformation.
/// </summary>
public sealed class Mesh3D
{
    internal Mesh3D(Vec3[] vertices, int[] indices, int[] faceStart, int[] faceCount, float[] faceTag, byte[] faceSlot, float[] faceBias)
    {
        Vertices = vertices;
        Indices = indices;
        FaceStart = faceStart;
        FaceCount = faceCount;
        FaceTag = faceTag;
        FaceSlot = faceSlot;
        FaceBias = faceBias;
    }

    public Vec3[] Vertices { get; }

    internal int[] Indices { get; }

    internal int[] FaceStart { get; }

    internal int[] FaceCount { get; }

    internal float[] FaceTag { get; }

    internal byte[] FaceSlot { get; }

    internal float[] FaceBias { get; }

    public int Faces => FaceStart.Length;

    /// <summary>Same topology with its own vertex array, for per-frame deformation of a shared base mesh.</summary>
    public Mesh3D CloneGeometry() =>
        new((Vec3[])Vertices.Clone(), Indices, FaceStart, FaceCount, FaceTag, FaceSlot, FaceBias);
}

/// <summary>Builds a <see cref="Mesh3D"/>. Faces are wound automatically so their normal agrees with an outward hint.</summary>
public sealed class MeshBuilder3D
{
    private readonly List<Vec3> _vertices = new();
    private readonly List<int> _indices = new();
    private readonly List<int> _start = new();
    private readonly List<int> _count = new();
    private readonly List<float> _tag = new();
    private readonly List<byte> _slot = new();
    private readonly List<float> _bias = new();

    public int VertexCount => _vertices.Count;

    public int Vertex(Vec3 p)
    {
        _vertices.Add(p);
        return _vertices.Count - 1;
    }

    public int Vertex(float x, float y, float z) => Vertex(new Vec3(x, y, z));

    public Vec3 this[int index] => _vertices[index];

    /// <summary>
    /// Adds a convex face. If its Newell normal points against <paramref name="outward"/> the winding is reversed,
    /// so the renderer can back-face cull reliably.
    /// </summary>
    public void Face(Vec3 outward, float tag, int slot, float bias, params int[] indices)
    {
        if (indices.Length < 3) return;
        var normal = Newell(indices);
        _start.Add(_indices.Count);
        _count.Add(indices.Length);
        _tag.Add(tag);
        _slot.Add((byte)slot);
        _bias.Add(bias);

        if (Vec3.Dot(normal, outward) < 0f)
        {
            for (int i = indices.Length - 1; i >= 0; i--)
                _indices.Add(indices[i]);
        }
        else
        {
            _indices.AddRange(indices);
        }
    }

    public void Face(Vec3 outward, float tag, int slot, params int[] indices) => Face(outward, tag, slot, 0f, indices);

    /// <summary>Centroid of the given vertices.</summary>
    public Vec3 Center(params int[] indices)
    {
        var sum = Vec3.Zero;
        foreach (var i in indices)
            sum += _vertices[i];
        return sum * (1f / indices.Length);
    }

    /// <summary>Appends another builder's geometry, offset and transformed.</summary>
    public void Append(Mesh3D mesh, Mat3 rotation, Vec3 offset, int slotOverride = -1)
    {
        var baseIndex = _vertices.Count;
        foreach (var v in mesh.Vertices)
            _vertices.Add(rotation.Transform(v) + offset);
        for (int f = 0; f < mesh.Faces; f++)
        {
            _start.Add(_indices.Count);
            _count.Add(mesh.FaceCount[f]);
            _tag.Add(mesh.FaceTag[f]);
            _slot.Add(slotOverride >= 0 ? (byte)slotOverride : mesh.FaceSlot[f]);
            _bias.Add(mesh.FaceBias[f]);
            for (int k = 0; k < mesh.FaceCount[f]; k++)
                _indices.Add(mesh.Indices[mesh.FaceStart[f] + k] + baseIndex);
        }
    }

    public Mesh3D Build() => new(
        _vertices.ToArray(),
        _indices.ToArray(),
        _start.ToArray(),
        _count.ToArray(),
        _tag.ToArray(),
        _slot.ToArray(),
        _bias.ToArray());

    private Vec3 Newell(int[] indices)
    {
        float nx = 0, ny = 0, nz = 0;
        for (int i = 0; i < indices.Length; i++)
        {
            var a = _vertices[indices[i]];
            var b = _vertices[indices[(i + 1) % indices.Length]];
            nx += (a.Y - b.Y) * (a.Z + b.Z);
            ny += (a.Z - b.Z) * (a.X + b.X);
            nz += (a.X - b.X) * (a.Y + b.Y);
        }
        return new Vec3(nx, ny, nz);
    }
}
