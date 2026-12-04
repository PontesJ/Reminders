using Android.Content;

namespace MeusLembretes.Mobile;

/// <summary>Recebe o alarme do lembrete (mostra a notificação e agenda o próximo) e o botão "Parar".</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public class LembreteReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        if (!Guid.TryParse(intent.GetStringExtra(Alarmes.ExtraId), out var id)) return;

        var store = Alarmes.Store(context);
        switch (intent.Action)
        {
            case Alarmes.AcaoDisparar:
                var l = store.Get(id);
                if (l is null || !l.Ativo) return;
                Alarmes.Mostrar(context, l);
                store.RegistrarDisparo(id, DateTime.Now);
                // Margem de 30 s: se o alarme chegar um pouco adiantado, não agenda o mesmo horário de novo.
                Alarmes.Agendar(context, l, DateTime.Now.AddSeconds(30));
                break;

            case Alarmes.AcaoParar:
                if (store.Get(id) is not null) store.SetAtivo(id, false);
                Alarmes.Cancelar(context, id);
                break;
        }
    }
}
