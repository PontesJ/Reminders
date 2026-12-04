using MeusLembretes.Data;
using MeusLembretes.Mobile.Services;
using MeusLembretes.Services;

namespace MeusLembretes.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif

        // Dados: arquivo JSON na pasta privada do app (o mesmo que o alarme lê em segundo plano)
        builder.Services.AddSingleton(_ => new LembreteStore(Alarmes.CaminhoDados(Android.App.Application.Context)));

        // Notificações e alarmes do Android
        builder.Services.AddSingleton<INotificador, AndroidNotificador>();

        // Troca de arquivos (compartilhar / escolher)
        builder.Services.AddSingleton<IFileExchange, MauiFileExchange>();

        var app = builder.Build();

        // Reagenda tudo ao abrir: "Forçar parada" e algumas limpezas de bateria apagam os alarmes.
        Alarmes.ReagendarTodos(Android.App.Application.Context);

        return app;
    }
}
