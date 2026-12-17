namespace FileIndexer.Models;

public class FileEntry
{
    public string FullPath { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime Created { get; set; }
    public DateTime Modified { get; set; }
    public string? ContentPreview { get; set; }
    public string Category { get; set; } = "Other";

    public string SizeHuman => FormatSize(SizeBytes);

    public static string FormatSize(long bytes)
    {
        if (bytes < 0) return "0 Б";
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        double size = bytes;
        int order = 0;

        while (size >= 1024 && order < units.Length - 1)
        {
            order++;
            size /= 1024;
        }

        return order == 0 ? $"{size:0} {units[order]}" : $"{size:0.##} {units[order]}";
    }
}
