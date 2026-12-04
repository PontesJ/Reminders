using MeusLembretes.Models;

namespace MeusLembretes.Services;

/// <summary>Arquivo escolhido no celular.</summary>
public record ArquivoEscolhido(string Nome, byte[] Conteudo);

/// <summary>Troca de arquivos com o celular (compartilhar / escolher arquivo).</summary>
public interface IFileExchange
{
    /// <summary>Abre o "Compartilhar" do Android com o arquivo (Drive, WhatsApp, Arquivos...).</summary>
    Task ShareTextFileAsync(string fileName, string content);

    /// <summary>Abre o seletor de arquivos e devolve o arquivo, ou null se cancelar.</summary>
    Task<ArquivoEscolhido?> PickFileAsync(string titulo);
}

/// <param name="Notificacoes">O app pode mostrar notificações.</param>
/// <param name="AlarmeExato">O Android deixa agendar no horário exato (senão pode atrasar alguns minutos).</param>
/// <param name="SemRestricaoBateria">O app está fora da otimização de bateria (a Samsung atrasa ou corta os avisos sem isso).</param>
public record StatusPermissoes(bool Notificacoes, bool AlarmeExato, bool SemRestricaoBateria)
{
    public bool TudoOk => Notificacoes && AlarmeExato && SemRestricaoBateria;
}

/// <summary>Agenda as notificações no sistema (alarmes do Android).</summary>
public interface INotificador
{
    /// <summary>Agenda o próximo aviso do lembrete (ou cancela, se desligado / sem mais avisos).</summary>
    void Agendar(Lembrete l);

    /// <summary>Cancela o alarme e tira a notificação da tela.</summary>
    void Cancelar(Guid id);

    /// <summary>Mostra a notificação agora, sem mexer no agendamento.</summary>
    void Testar(Lembrete l);

    StatusPermissoes Status();

    /// <summary>Pede a permissão de notificação (Android 13+). Devolve se ficou permitido.</summary>
    Task<bool> PedirPermissaoNotificacaoAsync();

    /// <summary>Pede pra tirar o app da otimização de bateria.</summary>
    void PedirSemRestricaoBateria();

    /// <summary>Abre a tela do app nas configurações do Android.</summary>
    void AbrirConfiguracoes();
}
