using MeusLembretes.Services;

namespace MeusLembretes.Mobile.Services;

public class MauiFileExchange : IFileExchange
{
    public async Task ShareTextFileAsync(string fileName, string content)
    {
        // O arquivo precisa estar no cache do app pra ser compartilhado.
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllTextAsync(path, content);

        await MainThread.InvokeOnMainThreadAsync(() =>
            Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Exportar backup do Lembretes",
                File = new ShareFile(path, "application/json")
            }));
    }

    public async Task<ArquivoEscolhido?> PickFileAsync(string titulo)
    {
        // Sem filtro de tipo: alguns gerenciadores de arquivo não reconhecem .json.
        // O conteúdo é validado depois.
        var file = await MainThread.InvokeOnMainThreadAsync(() =>
            FilePicker.Default.PickAsync(new PickOptions { PickerTitle = titulo }));
        if (file is null) return null;

        await using var stream = await file.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        return new ArquivoEscolhido(file.FileName, ms.ToArray());
    }
}
