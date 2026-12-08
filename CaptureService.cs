using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Hardware.Display;
using Android.Media.Projection;
using Android.Opengl;
using Android.Runtime;
using Android.OS;
using Android.Views;

namespace MachoAlfawe;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaProjection)]
public class CaptureService : Service
{
    MediaProjection? _projection;
    VirtualDisplay? _display;
    GLSurfaceView? _view;
    IWindowManager? _wm;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        StartForeground(1, CriarNotificacao(), ForegroundService.TypeMediaProjection);

        var code = intent!.GetIntExtra("code", 0);
        var data = (Intent)intent.GetParcelableExtra("data", Java.Lang.Class.FromType(typeof(Intent)))!;
        var mpm = (MediaProjectionManager)GetSystemService(MediaProjectionService)!;
        _projection = mpm.GetMediaProjection(code, data)!;
        _projection.RegisterCallback(new StopCb(this), null); // obrigatório no Android 14+, inofensivo no 13

        _wm = GetSystemService(WindowService)!.JavaCast<IWindowManager>();
        var b = _wm.CurrentWindowMetrics.Bounds;
        int w = b.Width(), h = b.Height();
        int dpi = (int)Resources!.DisplayMetrics!.DensityDpi;

        var renderer = new Renderer(w, h, surface =>
            _display = _projection!.CreateVirtualDisplay("macho", w, h, dpi,
                (DisplayFlags)(int)VirtualDisplayFlags.AutoMirror, surface, null, null));

        _view = new GLSurfaceView(this);
        _view.SetEGLContextClientVersion(2);
        _view.SetRenderer(renderer);
        _view.RenderMode = Rendermode.WhenDirty;
        renderer.View = _view;

        // Toque passa direto para o jogo
        var lp = new WindowManagerLayoutParams(
            ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent,
            WindowManagerTypes.ApplicationOverlay,
            WindowManagerFlags.NotFocusable | WindowManagerFlags.NotTouchable |
            WindowManagerFlags.LayoutInScreen | WindowManagerFlags.LayoutNoLimits,
            Format.Translucent);
        _wm.AddView(_view, lp);

        return StartCommandResult.NotSticky;
    }

    Notification CriarNotificacao()
    {
        var nm = (NotificationManager)GetSystemService(NotificationService)!;
        nm.CreateNotificationChannel(new NotificationChannel("macho", "Macho Alfawe", NotificationImportance.Low));
        return new Notification.Builder(this, "macho")
            .SetContentTitle("Macho Alfawe ativo")
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)!
            .Build()!;
    }

    public override void OnDestroy()
    {
        if (_view != null) _wm?.RemoveView(_view);
        _display?.Release();
        _projection?.Stop();
        base.OnDestroy();
    }

    class StopCb : MediaProjection.Callback
    {
        readonly CaptureService _s;
        public StopCb(CaptureService s) { _s = s; }
        public override void OnStop() => _s.StopSelf();
    }
}
