using Android.App;
using Android.Content;
using Android.Media.Projection;
using Android.OS;
using Android.Provider;
using Android.Widget;

[assembly: UsesPermission(Name = "android.permission.SYSTEM_ALERT_WINDOW")]
[assembly: UsesPermission(Name = "android.permission.FOREGROUND_SERVICE")]
[assembly: UsesPermission(Name = "android.permission.FOREGROUND_SERVICE_MEDIA_PROJECTION")]
[assembly: UsesPermission(Name = "android.permission.POST_NOTIFICATIONS")]

namespace MachoAlfawe;

[Activity(Label = "Macho Alfawe", MainLauncher = true, Exported = true)]
public class MainActivity : Activity
{
    const int ReqProjection = 1001;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        RequestPermissions(new[] { "android.permission.POST_NOTIFICATIONS" }, 0);

        var btn = new Button(this) { Text = "Iniciar filtro" };
        btn.Click += (_, _) => Iniciar();
        SetContentView(btn);
    }

    void Iniciar()
    {
        if (!Settings.CanDrawOverlays(this))
        {
            StartActivity(new Intent(Settings.ActionManageOverlayPermission,
                Android.Net.Uri.Parse("package:" + PackageName)));
            return;
        }
        var mpm = (MediaProjectionManager)GetSystemService(MediaProjectionService)!;
        StartActivityForResult(mpm.CreateScreenCaptureIntent(), ReqProjection);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != ReqProjection || resultCode != Result.Ok || data == null) return;

        var i = new Intent(this, typeof(CaptureService));
        i.PutExtra("code", (int)resultCode);
        i.PutExtra("data", data);
        StartForegroundService(i);
        MoveTaskToBack(true);
    }
}
