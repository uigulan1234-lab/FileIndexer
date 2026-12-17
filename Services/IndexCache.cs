using System.IO;
using System.Text.Json;
using FileIndexer.Models;

namespace FileIndexer.Services;

public static class IndexCache
{
    public static string DefaultCachePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FileIndexer",
            "index.json");

    public static void Save(string path, List<FileEntry> entries)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(entries, new JsonSerializerOptions
        {
            WriteIndented = false
        });
        File.WriteAllText(path, json);
    }

    public static List<FileEntry> Load(string path)
    {
        if (!File.Exists(path))
            return [];

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<FileEntry>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
