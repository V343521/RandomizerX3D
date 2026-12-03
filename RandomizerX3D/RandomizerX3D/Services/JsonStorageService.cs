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

    public async Task<(T Data, string? ErrorMessage)> LoadAsync<T>(string fileName) where T : new()
    {
        var filePath = Path.Combine(_dataFolder, fileName);

        if (!File.Exists(filePath))
        {
            var defaultData = new T();
            await SaveAsync(fileName, defaultData);
            return (defaultData, null);
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<T>(json, _options);
            return data != null
                ? (data, null)
                : (new T(), $"Файл {fileName} пуст.");
        }
        catch (Exception ex)
        {
            // Не перезаписываем поврежденный файл! Возвращаем ошибку для UI
            return (new T(), $"Ошибка чтения файла {fileName}: файл повреждён ({ex.Message}).");
        }
    }

    public async Task SaveAsync<T>(string fileName, T data)
    {
        var filePath = Path.Combine(_dataFolder, fileName);
        var tempPath = filePath + ".tmp";

        var json = JsonSerializer.Serialize(data, _options);
        await File.WriteAllTextAsync(tempPath, json);
        File.Move(tempPath, filePath, overwrite: true);
    }
}
