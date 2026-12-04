using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using MeusLembretes.Models;
using MeusLembretes.Services;

namespace MeusLembretes.Mobile;

public class AndroidNotificador : INotificador
{
    private static Context Ctx => Android.App.Application.Context;

    public void Agendar(Lembrete l) => Alarmes.Agendar(Ctx, l);

    public void Cancelar(Guid id) => Alarmes.Cancelar(Ctx, id);

    public void Testar(Lembrete l) => Alarmes.Mostrar(Ctx, l);

    public StatusPermissoes Status()
    {
        var notificacoes = NotificationManagerCompat.From(Ctx).AreNotificationsEnabled();
        var pm = (PowerManager)Ctx.GetSystemService(Context.PowerService)!;
        var bateria = pm.IsIgnoringBatteryOptimizations(Ctx.PackageName);
        return new StatusPermissoes(notificacoes, Alarmes.PodeAlarmeExato(Ctx), bateria);
    }

    public async Task<bool> PedirPermissaoNotificacaoAsync()
    {
        // Android 13+ pergunta; nas versões anteriores já vem permitido.
        var status = await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.PostNotifications>());
        return status == PermissionStatus.Granted && NotificationManagerCompat.From(Ctx).AreNotificationsEnabled();
    }

    public void PedirSemRestricaoBateria()
    {
        // Abre o diálogo "Permitir que o app sempre seja executado em segundo plano?".
        var intent = new Intent(Android.Provider.Settings.ActionRequestIgnoreBatteryOptimizations,
            Android.Net.Uri.Parse("package:" + Ctx.PackageName));
        intent.AddFlags(ActivityFlags.NewTask);
        try { Ctx.StartActivity(intent); }
        catch (ActivityNotFoundException) { AbrirConfiguracoes(); }
    }

    public void AbrirConfiguracoes() => AppInfo.Current.ShowSettingsUI();
}
