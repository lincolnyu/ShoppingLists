using System.Text.Json;

namespace ShoppingLists.Core;

public class JsonFileStore : IDataStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public JsonFileStore(string path) => _path = path;

    public async Task<ShoppingData> LoadAsync()
    {
        if (!File.Exists(_path)) return new ShoppingData();
        try
        {
            await using var stream = File.OpenRead(_path);
            return await JsonSerializer.DeserializeAsync<ShoppingData>(stream, Options) ?? new ShoppingData();
        }
        catch (JsonException)
        {
            return new ShoppingData();
        }
    }

    public async Task SaveAsync(ShoppingData data)
    {
        // Saves are fired without awaiting from the UI; serialize them so two never share the temp file.
        await _saveLock.WaitAsync();
        try
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var tmp = _path + ".tmp";
            await using (var stream = File.Create(tmp))
            {
                await JsonSerializer.SerializeAsync(stream, data, Options);
            }
            File.Move(tmp, _path, overwrite: true);
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private readonly SemaphoreSlim _saveLock = new(1, 1);
}
