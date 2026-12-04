using System.Text.Json.Serialization;

namespace MeusLembretes.Models;

public enum UnidadeIntervalo
{
    Minutos,
    Horas
}

/// <summary>Um lembrete que fica mandando notificação de tempos em tempos.</summary>
public class Lembrete
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titulo { get; set; } = "";

    /// <summary>Texto da notificação (opcional).</summary>
    public string Mensagem { get; set; } = "";

    /// <summary>Desligado: não manda nada, mas continua salvo.</summary>
    public bool Ativo { get; set; } = true;

    // ---------- De quanto em quanto tempo ----------

    public int Intervalo { get; set; } = 30;
    public UnidadeIntervalo Unidade { get; set; } = UnidadeIntervalo.Minutos;

    // ---------- Quando fica mandando ----------

    /// <summary>false = o dia todo; true = só entre HoraInicio e HoraFim.</summary>
    public bool UsarJanela { get; set; }
    public TimeOnly HoraInicio { get; set; } = new(8, 0);

    /// <summary>Último horário em que ainda avisa. Se for menor que HoraInicio, a janela passa da meia-noite.</summary>
    public TimeOnly HoraFim { get; set; } = new(22, 0);

    /// <summary>Dias da semana em que avisa.</summary>
    public List<DayOfWeek> Dias { get; set; } = [.. Enum.GetValues<DayOfWeek>()];

    /// <summary>A partir de quando começa a avisar. Sem janela, os avisos contam a partir daqui.</summary>
    public DateTime Inicio { get; set; } = Agenda.Minuto(DateTime.Now);

    /// <summary>Até quando avisa (null = sem fim).</summary>
    public DateTime? Fim { get; set; }

    public DateTime? UltimoDisparo { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.Now;
    public DateTime AtualizadoEm { get; set; } = DateTime.Now;

    [JsonIgnore]
    public TimeSpan Periodo => Unidade == UnidadeIntervalo.Horas
        ? TimeSpan.FromHours(Intervalo)
        : TimeSpan.FromMinutes(Intervalo);
}
