namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>The app logo in 3D: a crystal flame on a plinth, circled by a metal ring and gems.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public sealed class FlameScene3D : SceneView3D
{
    private readonly Mesh3D _flame = MeshFactory3D.CrystalFlame(9, 8, 1.7f, 0.55f, 1.6f, 0.2f, 7);
    private readonly Mesh3D _core = MeshFactory3D.CrystalFlame(6, 5, 1.0f, 0.3f, -1.2f, 0.12f, 3, 1);
    private readonly Mesh3D _ring = MeshFactory3D.Torus(1.05f, 0.035f, 0.05f, 40, 5, 2);
    private readonly Mesh3D _gem = MeshFactory3D.Gem(0.11f, 6, 1);
    private readonly Mesh3D _plinth = MeshFactory3D.Plinth(0.7f, 0.16f, 8, 2);
    private readonly Material3D[] _materials = { new(), new(), new() };

    protected override float SceneRadius => 1.25f;

    protected override float ShadowY => -1.12f;

    protected override void UpdateMaterials()
    {
        _materials[0] = new Material3D
        {
            ColorA = Primary, ColorB = Vec3.Lerp(Primary, new Vec3(1f, 0.65f, 0.2f), 0.65f),
            Alpha = 0.72f, FresnelAlpha = 0.25f, DoubleSided = true, Emissive = 0.18f,
            Shininess = 60f, Specular = 0.9f, EdgeGlow = 0.22f, Glint = 0.12f
        };
        _materials[1] = new Material3D
        {
            ColorA = new Vec3(1f, 0.85f, 0.45f), ColorB = Secondary,
            Emissive = 0.55f, Shininess = 50f, Glint = 0.1f
        };
        _materials[2] = new Material3D
        {
            ColorA = Metal, ColorB = Metal, Metallic = 1f, Reflect = 0.7f, Shininess = 70f, Specular = 1f
        };
    }

    protected override void Compose(Renderer3D renderer, Mat3 view, float time)
    {
        var breathe = 1f + MathF.Sin(time * 2.3f) * 0.025f;
        var lift = MathF.Sin(time * 1.4f) * 0.03f;

        renderer.Submit(_plinth, view, view.Transform(new Vec3(0f, -1.02f, 0f)), _materials);
        renderer.Submit(_core, view * Mat3.RotationY(-time * 0.9f), view.Transform(new Vec3(0f, lift - 0.25f, 0f)), _materials);
        renderer.Submit(_flame, view * Mat3.Scale(breathe), view.Transform(new Vec3(0f, lift, 0f)), _materials);

        var orbit = Mat3.RotationZ(0.28f) * Mat3.RotationY(time * 0.5f);
        renderer.Submit(_ring, view * orbit, view.Transform(new Vec3(0f, -0.3f, 0f)), _materials);

        for (var i = 0; i < 3; i++)
        {
            var angle = time * 0.8f + i * MathF.PI * 2f / 3f;
            var position = new Vec3(MathF.Cos(angle) * 1.05f, 0.25f + MathF.Sin(angle * 2f) * 0.18f, MathF.Sin(angle) * 1.05f);
            renderer.Submit(_gem, view * Mat3.RotationY(angle * 2f), view.Transform(position), _materials);
        }
    }
}
