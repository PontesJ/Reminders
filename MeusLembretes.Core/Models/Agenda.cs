using System.Globalization;

namespace MeusLembretes.Models;

/// <summary>
/// Calcula quando cada lembrete avisa. O Android só agenda o próximo aviso; quando ele dispara,
/// o próximo é calculado de novo a partir da hora atual (avisos perdidos com o celular desligado
/// não ficam acumulados).
/// </summary>
public static class Agenda
{
    public static DateTime Minuto(DateTime d) => new(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0, d.Kind);

    /// <summary>Primeiro aviso depois de <paramref name="depoisDe"/>, ou null se não houver mais nenhum.</summary>
    public static DateTime? Proximo(Lembrete l, DateTime depoisDe)
    {
        if (!l.Ativo || l.Intervalo <= 0 || l.Dias.Count == 0) return null;

        var p = l.Periodo;
        var inicio = Minuto(l.Inicio);
        // O aviso tem que ser depois de "depoisDe" e não antes do início.
        var apos = depoisDe < inicio ? inicio.AddTicks(-1) : depoisDe;

        var t = l.UsarJanela ? NaJanela(l, inicio, apos, p) : Continuo(l, inicio, apos, p);
        if (t is null || (l.Fim is DateTime fim && t > fim)) return null;
        return t;
    }

    /// <summary>Os próximos <paramref name="n"/> avisos (para a prévia na tela).</summary>
    public static List<DateTime> Proximos(Lembrete l, DateTime depoisDe, int n)
    {
        var lista = new List<DateTime>();
        var ultimo = depoisDe;
        while (lista.Count < n && Proximo(l, ultimo) is DateTime t)
        {
            lista.Add(t);
            ultimo = t;
        }
        return lista;
    }

    /// <summary>Sem janela: início, início + intervalo, início + 2×intervalo... pulando os dias desmarcados.</summary>
    private static DateTime? Continuo(Lembrete l, DateTime inicio, DateTime apos, TimeSpan p)
    {
        var t = PrimeiroDepois(inicio, apos, p);
        for (var i = 0; i < 400; i++)
        {
            if (l.Dias.Contains(t.DayOfWeek)) return t;
            if (l.Fim is DateTime fim && t > fim) return null;
            // Dia desmarcado: primeiro aviso a partir da meia-noite seguinte.
            t = PrimeiroDepois(inicio, t.Date.AddDays(1).AddTicks(-1), p);
        }
        return null;
    }

    /// <summary>
    /// Com janela: em cada dia marcado, avisa na HoraInicio e depois a cada intervalo até a HoraFim.
    /// Se a janela passa da meia-noite (ex.: 22:00 às 02:00), ela pertence ao dia em que começa.
    /// </summary>
    private static DateTime? NaJanela(Lembrete l, DateTime inicio, DateTime apos, TimeSpan p)
    {
        var passaMeiaNoite = l.HoraFim <= l.HoraInicio;
        // Começa no dia anterior por causa da janela que passa da meia-noite.
        for (var d = apos.Date.AddDays(-1); d <= apos.Date.AddDays(8); d = d.AddDays(1))
        {
            if (!l.Dias.Contains(d.DayOfWeek)) continue;
            var ini = d + l.HoraInicio.ToTimeSpan();
            var fim = d + l.HoraFim.ToTimeSpan();
            if (passaMeiaNoite) fim = fim.AddDays(1);

            var t = PrimeiroDepois(ini, apos, p);
            if (t <= fim) return t;
        }
        return null;
    }

    /// <summary>Primeiro horário âncora + k×período (k ≥ 0) que fica depois de "apos".</summary>
    private static DateTime PrimeiroDepois(DateTime ancora, DateTime apos, TimeSpan p)
    {
        if (apos < ancora) return ancora;
        var k = (apos - ancora).Ticks / p.Ticks + 1;
        return ancora + TimeSpan.FromTicks(k * p.Ticks);
    }

    // ---------- Textos ----------

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    public static readonly string[] DiasCurtos = ["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"];

    /// <summary>"A cada 30 min · das 08:00 às 22:00 · Seg a Sex"</summary>
    public static string Descrever(Lembrete l)
    {
        var partes = new List<string> { "A cada " + Intervalo(l) };
        if (l.UsarJanela) partes.Add($"das {l.HoraInicio:HH\\:mm} às {l.HoraFim:HH\\:mm}");
        partes.Add(DescreverDias(l.Dias));
        if (l.Fim is DateTime f) partes.Add($"até {f:dd/MM HH\\:mm}");
        return string.Join(" · ", partes);
    }

    public static string Intervalo(Lembrete l) => l.Unidade == UnidadeIntervalo.Horas
        ? $"{l.Intervalo} h"
        : $"{l.Intervalo} min";

    public static string DescreverDias(IReadOnlyCollection<DayOfWeek> dias)
    {
        var set = dias.ToHashSet();
        if (set.Count == 7) return "todos os dias";
        if (set.Count == 0) return "nenhum dia";
        DayOfWeek[] util = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        if (set.Count == 5 && util.All(set.Contains)) return "Seg a Sex";
        if (set.Count == 2 && set.Contains(DayOfWeek.Saturday) && set.Contains(DayOfWeek.Sunday)) return "fim de semana";
        // Começa a lista na segunda-feira.
        return string.Join(", ", Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7)).Where(set.Contains).Select(d => DiasCurtos[(int)d]));
    }

    /// <summary>"hoje 14:30", "amanhã 08:00", "Seg, 07/12 08:00"</summary>
    public static string Quando(DateTime t, DateTime agora)
    {
        var dias = (t.Date - agora.Date).Days;
        var hora = t.ToString("HH:mm", PtBr);
        return dias switch
        {
            0 => $"hoje {hora}",
            1 => $"amanhã {hora}",
            _ => $"{DiasCurtos[(int)t.DayOfWeek]}, {t:dd/MM} {hora}"
        };
    }
}
