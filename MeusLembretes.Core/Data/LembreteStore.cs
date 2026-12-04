using System.Text.Json;
using System.Text.Json.Serialization;
using MeusLembretes.Models;

namespace MeusLembretes.Data;

/// <summary>
/// Guarda os lembretes num arquivo JSON na pasta privada do app.
/// Diferente do Finance, relê o arquivo a cada consulta: a notificação (botão "Parar") e o
/// agendamento rodam fora das telas e também mexem no arquivo, então não dá pra confiar numa
/// cópia em memória. O arquivo é pequeno, então isso é barato.
/// </summary>
public class LembreteStore
{
    private static readonly Lock Trava = new();

    /// <summary>Avisa as telas abertas que algo mudou (ex.: tocou em "Parar" na notificação).</summary>
    public static event Action? Alterado;

    private readonly string _path;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public LembreteStore(string filePath)
    {
        _path = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
    }

    public List<Lembrete> GetAll()
    {
        lock (Trava) return Ler().OrderBy(x => x.Titulo, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public int Count { get { lock (Trava) return Ler().Count; } }

    public Lembrete? Get(Guid id)
    {
        lock (Trava) return Ler().FirstOrDefault(x => x.Id == id);
    }

    public void Save(Lembrete item)
    {
        Alterar(itens =>
        {
            item.AtualizadoEm = DateTime.Now;
            var idx = itens.FindIndex(x => x.Id == item.Id);
            if (idx >= 0) itens[idx] = Clone(item);
            else itens.Add(Clone(item));
        });
    }

    public void Delete(Guid id) => Alterar(itens => itens.RemoveAll(x => x.Id == id));

    public void SetAtivo(Guid id, bool ativo) => Alterar(itens =>
    {
        if (itens.FirstOrDefault(x => x.Id == id) is { } l) { l.Ativo = ativo; l.AtualizadoEm = DateTime.Now; }
    });

    public void RegistrarDisparo(Guid id, DateTime quando) => Alterar(itens =>
    {
        if (itens.FirstOrDefault(x => x.Id == id) is { } l) l.UltimoDisparo = quando;
    });

    // ---------- Backup ----------

    public string ExportJson()
    {
        lock (Trava) return JsonSerializer.Serialize(Ler(), JsonOpts);
    }

    /// <summary>Lê um backup sem aplicar. Lança exceção com mensagem amigável se o arquivo não servir.</summary>
    public static List<Lembrete> ParseBackup(string json)
    {
        const string msg = "Esse arquivo não é um backup válido do Lembretes.";
        List<Lembrete>? itens;
        try { itens = JsonSerializer.Deserialize<List<Lembrete>>(json, JsonOpts); }
        catch (JsonException) { throw new InvalidOperationException(msg); }
        if (itens is null || itens.Any(l => l.Id == Guid.Empty || l.Intervalo <= 0))
            throw new InvalidOperationException(msg);
        return itens;
    }

    /// <summary>Substitui tudo. Antes guarda o estado atual em "lembretes.antes-da-importacao.json".</summary>
    public void ReplaceAll(List<Lembrete> itens)
    {
        lock (Trava)
        {
            if (File.Exists(_path))
                File.Copy(_path, Path.Combine(Path.GetDirectoryName(_path)!, "lembretes.antes-da-importacao.json"), overwrite: true);
            Gravar(itens);
        }
        Alterado?.Invoke();
    }

    // ---------- Arquivo ----------

    private void Alterar(Action<List<Lembrete>> mudar)
    {
        lock (Trava)
        {
            var itens = Ler();
            mudar(itens);
            Gravar(itens);
        }
        Alterado?.Invoke();
    }

    private List<Lembrete> Ler()
    {
        if (!File.Exists(_path)) return [];
        try { return JsonSerializer.Deserialize<List<Lembrete>>(File.ReadAllText(_path), JsonOpts) ?? []; }
        catch (JsonException) { return []; }
    }

    private void Gravar(List<Lembrete> itens)
    {
        // Escreve num temporário e troca, pra não corromper o arquivo se cair no meio.
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(itens, JsonOpts));
        File.Move(tmp, _path, overwrite: true);
    }

    private static Lembrete Clone(Lembrete l) =>
        JsonSerializer.Deserialize<Lembrete>(JsonSerializer.Serialize(l, JsonOpts), JsonOpts)!;
}
