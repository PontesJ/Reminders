using Android.Content;

namespace MeusLembretes.Mobile;

/// <summary>
/// O Android apaga os alarmes ao reiniciar o celular. Reagenda tudo depois de ligar, depois de
/// atualizar o app e quando a hora ou o fuso mudam.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[Android.App.IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        Alarmes.ReagendarTodos(context);
    }
}
