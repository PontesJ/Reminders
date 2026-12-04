using Android.App;
using Android.Content;
using AndroidX.Core.App;
using MeusLembretes.Data;
using MeusLembretes.Models;

namespace MeusLembretes.Mobile;

/// <summary>
/// Alarmes e notificações do Android. Fica separado do AndroidNotificador porque também é usado
/// pelos receivers, que rodam sem as telas abertas (inclusive com o app fechado).
///
/// Funcionamento: cada lembrete tem só UM alarme agendado (o próximo aviso). Quando ele dispara,
/// o LembreteReceiver mostra a notificação e agenda o seguinte.
/// </summary>
public static class Alarmes
{
    public const string Canal = "lembretes";
    public const string AcaoDisparar = "com.joao.lembretes.DISPARAR";
    public const string AcaoParar = "com.joao.lembretes.PARAR";
    public const string ExtraId = "id";

    private const PendingIntentFlags Flags = PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable;

    /// <summary>Mesmo arquivo que o FileSystem.AppDataDirectory do MAUI usaria.</summary>
    public static string CaminhoDados(Context ctx) => Path.Combine(ctx.FilesDir!.AbsolutePath, "lembretes.json");

    public static LembreteStore Store(Context ctx) => new(CaminhoDados(ctx));

    /// <summary>Número da notificação e dos PendingIntents do lembrete (o hash do Guid é estável).</summary>
    public static int Codigo(Guid id) => id.GetHashCode();

    /// <summary>Agenda o próximo aviso depois de <paramref name="depoisDe"/> (ou cancela, se não houver).</summary>
    public static void Agendar(Context ctx, Lembrete l, DateTime? depoisDe = null)
    {
        var am = (AlarmManager)ctx.GetSystemService(Context.AlarmService)!;
        var pi = IntentAlarme(ctx, l.Id);
        am.Cancel(pi);

        if (Agenda.Proximo(l, depoisDe ?? DateTime.Now) is not DateTime t) return;
        var ms = new DateTimeOffset(t).ToUnixTimeMilliseconds();

        // "AllowWhileIdle": dispara mesmo com o celular parado (modo soneca).
        if (PodeAlarmeExato(am)) am.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pi);
        else am.SetAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pi);
    }

    public static void Cancelar(Context ctx, Guid id)
    {
        var am = (AlarmManager)ctx.GetSystemService(Context.AlarmService)!;
        am.Cancel(IntentAlarme(ctx, id));
        NotificationManagerCompat.From(ctx).Cancel(Codigo(id));
    }

    public static void ReagendarTodos(Context ctx)
    {
        foreach (var l in Store(ctx).GetAll()) Agendar(ctx, l);
    }

    public static bool PodeAlarmeExato(Context ctx) =>
        PodeAlarmeExato((AlarmManager)ctx.GetSystemService(Context.AlarmService)!);

    private static bool PodeAlarmeExato(AlarmManager am) =>
        !OperatingSystem.IsAndroidVersionAtLeast(31) || am.CanScheduleExactAlarms();

    private static PendingIntent IntentAlarme(Context ctx, Guid id)
    {
        var intent = new Intent(ctx, typeof(LembreteReceiver)).SetAction(AcaoDisparar).PutExtra(ExtraId, id.ToString());
        return PendingIntent.GetBroadcast(ctx, Codigo(id), intent, Flags)!;
    }

    // ---------- Notificação ----------

    public static void Mostrar(Context ctx, Lembrete l)
    {
        GarantirCanal(ctx);

        // Tocar na notificação abre o app (ou traz pra frente, se já estiver aberto).
        var abrir = ctx.PackageManager!.GetLaunchIntentForPackage(ctx.PackageName!)!;
        var piAbrir = PendingIntent.GetActivity(ctx, Codigo(l.Id), abrir, Flags);

        // Botão "Parar": desliga o lembrete sem abrir o app.
        var parar = new Intent(ctx, typeof(LembreteReceiver)).SetAction(AcaoParar).PutExtra(ExtraId, l.Id.ToString());
        var piParar = PendingIntent.GetBroadcast(ctx, Codigo(l.Id), parar, Flags);

        var texto = l.Mensagem != "" ? l.Mensagem : Agenda.Descrever(l);
        var n = new NotificationCompat.Builder(ctx, Canal)
            .SetSmallIcon(Resource.Drawable.ic_notificacao)
            .SetContentTitle(l.Titulo)
            .SetContentText(texto)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(texto))
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetCategory(NotificationCompat.CategoryReminder)
            .SetAutoCancel(true)
            .SetContentIntent(piAbrir)
            .AddAction(0, "Parar", piParar)
            .Build()!;

        // Mesmo número por lembrete: o aviso novo substitui o anterior em vez de empilhar.
        try { NotificationManagerCompat.From(ctx).Notify(Codigo(l.Id), n); }
        catch (Java.Lang.SecurityException) { }   // sem permissão de notificação
    }

    private static void GarantirCanal(Context ctx)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var nm = (NotificationManager)ctx.GetSystemService(Context.NotificationService)!;
        if (nm.GetNotificationChannel(Canal) is not null) return;

        var canal = new NotificationChannel(Canal, "Lembretes", NotificationImportance.High)
        {
            Description = "Avisos dos lembretes"
        };
        canal.EnableVibration(true);
        nm.CreateNotificationChannel(canal);
    }
}
