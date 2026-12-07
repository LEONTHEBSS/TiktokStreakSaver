namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>Surface description for flat-shaded faces. Colors are 0..1 RGB.</summary>
public sealed class Material3D
{
    /// <summary>Albedo at face tag 0.</summary>
    public Vec3 ColorA { get; set; } = Vec3.One;

    /// <summary>Albedo at face tag 1 (faces blend between A and B by their tag).</summary>
    public Vec3 ColorB { get; set; } = Vec3.One;

    public float Ambient { get; set; } = 0.25f;

    public float Diffuse { get; set; } = 0.9f;

    public float Specular { get; set; } = 0.6f;

    /// <summary>Blinn-Phong exponent. Higher = tighter, flashier facet highlights.</summary>
    public float Shininess { get; set; } = 32f;

    /// <summary>0 = dielectric (white highlights, Fresnel reflections), 1 = metal (tinted highlights and reflections).</summary>
    public float Metallic { get; set; }

    /// <summary>Strength of the studio environment reflection.</summary>
    public float Reflect { get; set; } = 0.35f;

    /// <summary>Grazing-angle rim light strength.</summary>
    public float Rim { get; set; } = 0.35f;

    public float Emissive { get; set; }

    public float Alpha { get; set; } = 1f;

    /// <summary>Extra opacity at grazing angles (glass looks denser at its silhouette).</summary>
    public float FresnelAlpha { get; set; }

    /// <summary>Draw back faces too (for translucent crystal); they are dimmed by <see cref="BackfaceDim"/>.</summary>
    public bool DoubleSided { get; set; }

    public float BackfaceDim { get; set; } = 0.5f;

    /// <summary>Opacity of a thin bright stroke along facet edges (0 = none).</summary>
    public float EdgeGlow { get; set; }

    /// <summary>Chance of a star glint on strongly lit facets (0 = never).</summary>
    public float Glint { get; set; }
}

/// <summary>Three-point studio lighting plus a procedural environment for reflections. All in view space.</summary>
public sealed class Lighting3D
{
    public Vec3 KeyDir { get; set; } = new Vec3(-0.45f, 0.75f, 0.55f).Normalized();

    public Vec3 KeyColor { get; set; } = new(1.05f, 1.0f, 0.95f);

    public Vec3 FillDir { get; set; } = new Vec3(0.8f, -0.1f, 0.45f).Normalized();

    public Vec3 FillColor { get; set; } = new(0.3f, 0.35f, 0.45f);

    public Vec3 RimColor { get; set; } = new(0.6f, 0.6f, 0.7f);

    public Vec3 AmbientColor { get; set; } = new(0.38f, 0.38f, 0.45f);

    public Vec3 EnvTop { get; set; } = new(0.85f, 0.87f, 0.92f);

    public Vec3 EnvHorizon { get; set; } = new(0.35f, 0.38f, 0.48f);

    public Vec3 EnvGround { get; set; } = new(0.05f, 0.05f, 0.07f);

    public Vec3 SoftboxDir { get; set; } = new Vec3(-0.5f, 0.6f, 0.62f).Normalized();

    public Vec3 SoftboxColor { get; set; } = new(1.6f, 1.55f, 1.5f);

    public Vec3 StripDir { get; set; } = new Vec3(0.85f, 0.15f, 0.5f).Normalized();

    public Vec3 StripColor { get; set; } = new(0.9f, 0.9f, 1.0f);

    /// <summary>Tints fill, rim and environment from the brand colors so reflections pick up the theme.</summary>
    public void Configure(Vec3 primary, Vec3 secondary)
    {
        FillColor = Vec3.Lerp(new Vec3(0.35f, 0.38f, 0.45f), secondary, 0.55f) * 0.55f;
        RimColor = Vec3.Lerp(Vec3.One, primary, 0.65f) * 0.85f;
        AmbientColor = Vec3.Lerp(new Vec3(0.32f, 0.33f, 0.4f), secondary, 0.15f);
        EnvHorizon = Vec3.Lerp(new Vec3(0.3f, 0.32f, 0.4f), secondary, 0.45f) * 0.8f;
        EnvGround = Vec3.Lerp(new Vec3(0.04f, 0.04f, 0.06f), primary, 0.18f);
        StripColor = Vec3.Lerp(Vec3.One, secondary, 0.4f) * 0.95f;
    }

    /// <summary>Radiance seen along reflected direction <paramref name="r"/>: sky gradient, dark floor, two light boxes.</summary>
    public Vec3 Environment(Vec3 r)
    {
        var y = r.Y;
        Vec3 col = y >= 0f
            ? Vec3.Lerp(EnvHorizon, EnvTop, MathF.Sqrt(Math.Min(y, 1f)))
            : Vec3.Lerp(EnvHorizon, EnvGround, Math.Min(1f, -y * 2.5f));

        var box = Vec3.Dot(r, SoftboxDir);
        if (box > 0.78f)
            col += SoftboxColor * Math3D.SmoothStep(0.78f, 0.96f, box);

        var strip = Vec3.Dot(r, StripDir);
        if (strip > 0.86f)
            col += StripColor * Math3D.SmoothStep(0.86f, 0.97f, strip);
        return col;
    }
}
