using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;

namespace RandomizerX3D.Services;

public class JsonStorageService
{
    private readonly string _dataFolder;
    private readonly JsonSerializerOptions _options;

    public JsonStorageService()
    {
        _dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(_dataFolder);
        _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    public async Task<(T Data, string? Error)> LoadAsync<T>(string fileName) where T : new()
    {
        var path = Path.Combine(_dataFolder, fileName);
        if (!File.Exists(path))
        {
            var empty = new T();
            await SaveAsync(fileName, empty);
            return (empty, null);
        }

        try
        {
            var json = await File.ReadAllTextAsync(path);
            var data = JsonSerializer.Deserialize<T>(json, _options);
            return data != null ? (data, null) : (new T(), $"Файл {fileName} пуст.");
        }
        catch (Exception ex)
        {
            return (new T(), $"Файл {fileName} повреждён: {ex.Message}");
        }
    }

    public async Task SaveAsync<T>(string fileName, T data)
    {
        var path = Path.Combine(_dataFolder, fileName);
        var tmp = path + ".tmp";
        await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(data, _options));
        File.Move(tmp, path, overwrite: true);
    }
}
