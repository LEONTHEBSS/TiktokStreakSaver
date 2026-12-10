using System.Diagnostics;

namespace TiktokStreakSaver.Views.ThreeD;

/// <summary>
/// Base for interactive software-3D views on <see cref="GraphicsView"/>.
/// <list type="bullet">
/// <item>Drag to rotate (yaw/pitch) with inertia on release; idles back to a slow turntable spin and a resting tilt.</item>
/// <item>Animates at ~30 fps only while loaded, its page is showing, the view is visible and the app is in the foreground.</item>
/// <item>When Preferences "ui_effects" is false (default true) it renders one still frame; dragging still turns it, without inertia.</item>
/// <item>Colors come from bindable properties (bind them to DynamicResource Primary/Accent for live theming).</item>
/// <item>If frames get expensive on a slow device it switches the renderer to a reduced mode automatically.</item>
/// </list>
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public abstract class SceneView3D : GraphicsView, IDrawable
{
    private const float MaxPitch = 1.15f;
    private const float MaxSpin = 14f;

    public static readonly BindableProperty PrimaryColorProperty = BindableProperty.Create(
        nameof(PrimaryColor), typeof(Color), typeof(SceneView3D), Color.FromArgb("#FE2C55"), propertyChanged: OnLookChanged);

    public static readonly BindableProperty SecondaryColorProperty = BindableProperty.Create(
        nameof(SecondaryColor), typeof(Color), typeof(SceneView3D), Color.FromArgb("#25F4EE"), propertyChanged: OnLookChanged);

    public static readonly BindableProperty MetalColorProperty = BindableProperty.Create(
        nameof(MetalColor), typeof(Color), typeof(SceneView3D), Color.FromArgb("#E3C27E"), propertyChanged: OnLookChanged);

    public static readonly BindableProperty ShowBackdropProperty = BindableProperty.Create(
        nameof(ShowBackdrop), typeof(bool), typeof(SceneView3D), true, propertyChanged: OnLookChanged);

    public static readonly BindableProperty AutoRotateProperty = BindableProperty.Create(
        nameof(AutoRotate), typeof(bool), typeof(SceneView3D), true);

    public static readonly BindableProperty IsInteractiveProperty = BindableProperty.Create(
        nameof(IsInteractive), typeof(bool), typeof(SceneView3D), true);

    public static readonly BindableProperty SpinSpeedProperty = BindableProperty.Create(
        nameof(SpinSpeed), typeof(double), typeof(SceneView3D), 0.45);

    public static readonly BindableProperty TiltProperty = BindableProperty.Create(
        nameof(Tilt), typeof(double), typeof(SceneView3D), 12.0, propertyChanged: OnLookChanged);

    public static readonly BindableProperty ZoomProperty = BindableProperty.Create(
        nameof(Zoom), typeof(double), typeof(SceneView3D), 1.0, propertyChanged: OnLookChanged);

    private readonly Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private Window? _window;
    private Page? _page;
    private TimeSpan _last;
    private bool _animating;
    private bool _effects = true;
    private bool _lookDirty = true;

    private float _yaw;
    private float _pitch;
    private float _yawVelocity;
    private float _pitchVelocity;
    private bool _dragging;
    private bool _dragLocked;
    private PointF _dragStart;
    private PointF _dragLast;
    private long _lastMoveTicks;

    private double _frameCostMs;
    private int _frames;

    private RadialGradientPaint? _glowPaint;
    private RadialGradientPaint? _glowPaint2;
    private RadialGradientPaint? _shadowPaint;

    protected SceneView3D()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        Renderer = new Renderer3D();
        _yaw = InitialYaw;
        _pitch = (float)(Tilt * Math.PI / 180.0);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
        CancelInteraction += OnCancelInteraction;
    }

    public Color PrimaryColor
    {
        get => (Color)GetValue(PrimaryColorProperty);
        set => SetValue(PrimaryColorProperty, value);
    }

    public Color SecondaryColor
    {
        get => (Color)GetValue(SecondaryColorProperty);
        set => SetValue(SecondaryColorProperty, value);
    }

    /// <summary>Base tone of metal parts (gold by default; try #D9DDE3 for platinum).</summary>
    public Color MetalColor
    {
        get => (Color)GetValue(MetalColorProperty);
        set => SetValue(MetalColorProperty, value);
    }

    /// <summary>Soft brand-colored glow and contact shadow behind the object.</summary>
    public bool ShowBackdrop
    {
        get => (bool)GetValue(ShowBackdropProperty);
        set => SetValue(ShowBackdropProperty, value);
    }

    public bool AutoRotate
    {
        get => (bool)GetValue(AutoRotateProperty);
        set => SetValue(AutoRotateProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    /// <summary>Idle turntable speed in radians per second.</summary>
    public double SpinSpeed
    {
        get => (double)GetValue(SpinSpeedProperty);
        set => SetValue(SpinSpeedProperty, value);
    }

    /// <summary>Resting camera elevation in degrees (positive looks down onto the object).</summary>
    public double Tilt
    {
        get => (double)GetValue(TiltProperty);
        set => SetValue(TiltProperty, value);
    }

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    protected Renderer3D Renderer { get; }

    /// <summary>Seconds of animation played so far.</summary>
    protected float Time { get; private set; } = 1.7f;

    protected float Yaw => _yaw;

    protected float Pitch => _pitch;

    /// <summary>Bounding radius of the scene in model units, used to fit it into the view.</summary>
    protected virtual float SceneRadius => 1.3f;

    /// <summary>Model-space Y of the floor for the contact shadow; NaN for none.</summary>
    protected virtual float ShadowY => float.NaN;

    protected virtual float ShadowRadius => 0.9f;

    /// <summary>Starting yaw, also the pose shown when effects are off.</summary>
    protected virtual float InitialYaw => -0.55f;

    protected Vec3 Primary { get; private set; } = Vec3.One;

    protected Vec3 Secondary { get; private set; } = Vec3.One;

    protected Vec3 Metal { get; private set; } = Vec3.One;

    /// <summary>Rebuild materials from <see cref="Primary"/>, <see cref="Secondary"/> and <see cref="Metal"/>.</summary>
    protected abstract void UpdateMaterials();

    /// <summary>Submit meshes for this frame. <paramref name="view"/> is the user's rotation (apply it last).</summary>
    protected abstract void Compose(Renderer3D renderer, Mat3 view, float time);

    /// <summary>Optional 2D drawing on top of the rendered scene.</summary>
    protected virtual void DrawOverlay(ICanvas canvas, RectF bounds, float time) { }

    /// <summary>Re-reads the effects switch and restarts or stops the animation. Call after toggling "ui_effects" while visible.</summary>
    public void Refresh()
    {
        Pause();
        Resume();
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = (float)Width;
        var height = (float)Height;
        if (width <= 0 || height <= 0)
        {
            width = dirtyRect.Width;
            height = dirtyRect.Height;
        }
        if (width <= 1 || height <= 1) return;

        var started = Stopwatch.GetTimestamp();
        if (_lookDirty)
        {
            _lookDirty = false;
            Primary = Vec3.FromColor(PrimaryColor ?? Color.FromArgb("#FE2C55"));
            Secondary = Vec3.FromColor(SecondaryColor ?? Color.FromArgb("#25F4EE"));
            Metal = Vec3.FromColor(MetalColor ?? Color.FromArgb("#E3C27E"));
            Renderer.Lighting.Configure(Primary, Secondary);
            BuildBackdropPaints();
            UpdateMaterials();
        }

        var size = Math.Min(width, height);
        var cx = width * 0.5f;
        var cy = height * 0.5f;
        var ppu = size * 0.47f * (float)Math.Clamp(Zoom, 0.2, 4.0) / SceneRadius;

        canvas.SaveState();
        canvas.Antialias = true;

        if (ShowBackdrop)
        {
            // Isolate the gradient paints: on Android they otherwise override later FillColor calls.
            canvas.SaveState();
            DrawBackdrop(canvas, cx, cy, size, ppu);
            canvas.RestoreState();
        }

        Renderer.Begin(cx, cy, ppu);
        var view = Mat3.RotationX(_pitch) * Mat3.RotationY(_yaw);
        Compose(Renderer, view, Time);
        Renderer.Render(canvas);
        DrawOverlay(canvas, new RectF(0, 0, width, height), Time);

        canvas.RestoreState();
        TrackCost(started);
    }

    private void DrawBackdrop(ICanvas canvas, float cx, float cy, float size, float ppu)
    {
        if (_glowPaint != null)
        {
            var r = size * 0.5f;
            var rect = new RectF(cx - r, cy - r, r * 2, r * 2);
            canvas.SetFillPaint(_glowPaint, rect);
            canvas.FillEllipse(rect);
        }
        if (_glowPaint2 != null)
        {
            var r = size * 0.3f;
            var ox = cx + size * 0.16f;
            var oy = cy - size * 0.12f;
            var rect = new RectF(ox - r, oy - r, r * 2, r * 2);
            canvas.SetFillPaint(_glowPaint2, rect);
            canvas.FillEllipse(rect);
        }

        if (_shadowPaint != null && !float.IsNaN(ShadowY))
        {
            // Floor point under the object, seen through the current pitch only (the floor does not yaw visibly).
            var floor = Mat3.RotationX(_pitch).Transform(new Vec3(0f, ShadowY, 0f));
            var center = Renderer.Project(floor);
            Renderer.Begin(cx, cy, ppu);
            var rx = ShadowRadius * ppu;
            var squash = Math.Clamp(MathF.Abs(MathF.Sin(_pitch)) * 0.9f + 0.08f, 0.08f, 1f);
            canvas.SaveState();
            canvas.Translate(center.X, center.Y);
            canvas.Scale(1f, squash);
            var rect = new RectF(-rx, -rx, rx * 2, rx * 2);
            canvas.SetFillPaint(_shadowPaint, rect);
            canvas.FillEllipse(rect);
            canvas.RestoreState();
        }
    }

    private void BuildBackdropPaints()
    {
        var p = PrimaryColor ?? Colors.HotPink;
        var s = SecondaryColor ?? Colors.Cyan;
        _glowPaint = new RadialGradientPaint
        {
            StartColor = p.WithAlpha(0.26f),
            EndColor = p.WithAlpha(0f),
            Center = new Point(0.5, 0.5),
            Radius = 0.5,
        };
        _glowPaint2 = new RadialGradientPaint
        {
            StartColor = s.WithAlpha(0.12f),
            EndColor = s.WithAlpha(0f),
            Center = new Point(0.5, 0.5),
            Radius = 0.5,
        };
        _shadowPaint = new RadialGradientPaint
        {
            StartColor = Colors.Black.WithAlpha(0.42f),
            EndColor = Colors.Black.WithAlpha(0f),
            Center = new Point(0.5, 0.5),
            Radius = 0.5,
        };
    }

    private void TrackCost(long started)
    {
        if (!_animating || Renderer.Reduced) return;
        var ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
        _frames++;
        _frameCostMs = _frames == 1 ? ms : _frameCostMs * 0.9 + ms * 0.1;
        // Leave headroom in the 33 ms budget for layout and the rest of the page.
        if (_frames > 30 && _frameCostMs > 18.0)
        {
            Renderer.Reduced = true;
        }
    }

    private static void OnLookChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (SceneView3D)bindable;
        view._lookDirty = true;
        view.Invalidate();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == IsVisibleProperty.PropertyName && IsLoaded)
        {
            if (IsVisible) Resume();
            else Pause();
        }
    }

    // ---- Touch: drag to rotate, inertia on release ----

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsInteractive || e.Touches.Length == 0) return;
        _dragging = true;
        _dragLocked = false;
        _dragStart = _dragLast = e.Touches[0];
        _lastMoveTicks = Stopwatch.GetTimestamp();
        // Grabbing catches the object: it stops under the finger.
        _yawVelocity = 0f;
        _pitchVelocity = 0f;
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (!_dragging || e.Touches.Length == 0) return;
        var p = e.Touches[0];
        var dx = p.X - _dragLast.X;
        var dy = p.Y - _dragLast.Y;
        _dragLast = p;

        if (!_dragLocked)
        {
            var tx = MathF.Abs(p.X - _dragStart.X);
            var ty = MathF.Abs(p.Y - _dragStart.Y);
            if (tx > 6f && tx > ty)
            {
                // A sideways drag is clearly meant for us: keep a parent ScrollView from stealing it.
                _dragLocked = true;
                SetParentIntercept(false);
            }
        }

        var radiansPerUnit = MathF.PI * 1.15f / MathF.Max((float)Width, 200f);
        var dYaw = dx * radiansPerUnit;
        var dPitch = dy * radiansPerUnit;
        _yaw = WrapAngle(_yaw + dYaw);
        _pitch = Math.Clamp(_pitch + dPitch, -MaxPitch, MaxPitch);

        var now = Stopwatch.GetTimestamp();
        var dt = MathF.Max((float)((now - _lastMoveTicks) / (double)Stopwatch.Frequency), 1f / 240f);
        _lastMoveTicks = now;
        _yawVelocity = _yawVelocity * 0.35f + Math.Clamp(dYaw / dt, -MaxSpin, MaxSpin) * 0.65f;
        _pitchVelocity = _pitchVelocity * 0.35f + Math.Clamp(dPitch / dt, -MaxSpin, MaxSpin) * 0.65f;

        if (!_animating) Invalidate();
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e) => EndDrag();

    private void OnCancelInteraction(object? sender, EventArgs e) => EndDrag();

    private void EndDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        SetParentIntercept(true);
        // A finger that rested before lifting should not fling.
        var idle = (Stopwatch.GetTimestamp() - _lastMoveTicks) / (double)Stopwatch.Frequency;
        if (idle > 0.08)
        {
            _yawVelocity = 0f;
            _pitchVelocity = 0f;
        }
    }

    private void SetParentIntercept(bool allow)
    {
#if ANDROID
        if (Handler?.PlatformView is Android.Views.View platform)
            platform.Parent?.RequestDisallowInterceptTouchEvent(!allow);
#endif
    }

    private void Step(float dt)
    {
        Time += dt;
        if (_dragging) return;

        // Fling decays into the idle turntable spin.
        var target = AutoRotate ? (float)SpinSpeed : 0f;
        _yawVelocity += (target - _yawVelocity) * Math3D.Damp(1.5f, dt);
        _yaw = WrapAngle(_yaw + _yawVelocity * dt);

        // Pitch settles back to the resting tilt on a soft, slightly under-damped spring.
        var rest = (float)(Tilt * Math.PI / 180.0);
        var accel = (rest - _pitch) * 12f - _pitchVelocity * 5.2f;
        _pitchVelocity += accel * dt;
        _pitch = Math.Clamp(_pitch + _pitchVelocity * dt, -MaxPitch, MaxPitch);
    }

    private static float WrapAngle(float a)
    {
        const float tau = MathF.PI * 2f;
        if (a > MathF.PI) a -= tau;
        else if (a < -MathF.PI) a += tau;
        return a;
    }

    // ---- Lifecycle: animate only while actually on screen ----

    private void OnLoaded(object? sender, EventArgs e)
    {
        Detach();

        Element? parent = Parent;
        while (parent != null && parent is not Page)
            parent = parent.Parent;
        _page = parent as Page;
        if (_page != null)
        {
            _page.Appearing += OnShown;
            _page.Disappearing += OnHidden;
        }

        _window = Window;
        if (_window != null)
        {
            _window.Stopped += OnHidden;
            _window.Resumed += OnShown;
        }

        Resume();
        Invalidate();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        Pause();
        Detach();
        _dragging = false;
    }

    private void Detach()
    {
        if (_page != null)
        {
            _page.Appearing -= OnShown;
            _page.Disappearing -= OnHidden;
            _page = null;
        }
        if (_window != null)
        {
            _window.Stopped -= OnHidden;
            _window.Resumed -= OnShown;
            _window = null;
        }
    }

    private void OnShown(object? sender, EventArgs e) => Refresh();

    private void OnHidden(object? sender, EventArgs e) => Pause();

    private void Resume()
    {
        var effects = Services.ThemeService.EffectsEnabled;
        if (!effects && _effects)
        {
            // Still frame in a flattering three-quarter pose.
            _yaw = InitialYaw;
            _pitch = (float)(Tilt * Math.PI / 180.0);
            _yawVelocity = _pitchVelocity = 0f;
        }
        _effects = effects;
        if (!_effects || !IsVisible) return;

        if (_timer == null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(33);
            _timer.Tick += OnTick;
        }
        _clock.Restart();
        _last = TimeSpan.Zero;
        _frames = 0;
        _animating = true;
        _timer.Start();
    }

    private void Pause()
    {
        _animating = false;
        _timer?.Stop();
        _clock.Stop();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var dt = Math.Min((float)(now - _last).TotalSeconds, 0.1f);
        _last = now;
        if (!IsVisible || dt <= 0f) return;
        Step(dt);
        Invalidate();
    }
}
