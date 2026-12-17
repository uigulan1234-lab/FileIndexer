using System.IO;
using System.Text;
using FileIndexer.Models;

namespace FileIndexer.Services;

public class FileScanner
{
    private const int PreviewCharsLimit = 4096;
    private const long MaxTextReadSizeBytes = 100L * 1024 * 1024;

    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".md", ".cs", ".json", ".xml", ".csv", ".html", ".css", ".js", ".config", ".ini", ".yaml", ".yml"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp"
    };

    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav", ".wma", ".aac", ".flac", ".ogg"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".wmv", ".avi", ".mkv", ".mov"
    };

    private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".rar", ".7z", ".tar", ".gz"
    };

    public async Task<List<FileEntry>> ScanAsync(
        IEnumerable<string> roots,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var result = new List<FileEntry>();
            if (roots is null) return result;

            foreach (var root in roots)
            {
                ct.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                    continue;

                Walk(root, result, progress, ct);
            }

            return result;
        }, ct);
    }

    private void Walk(
        string directory,
        List<FileEntry> result,
        IProgress<string>? progress,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        progress?.Report(directory);

        string[] files;
        string[] subdirs;

        try
        {
            files = Directory.GetFiles(directory);
            subdirs = Directory.GetDirectories(directory);
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        catch (PathTooLongException)
        {
            return;
        }
        catch (IOException)
        {
            return;
        }

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var entry = CreateEntry(file);
                if (entry is not null)
                    result.Add(entry);
            }
            catch (UnauthorizedAccessException) { }
            catch (PathTooLongException) { }
            catch (IOException) { }
            catch (Exception) { }
        }

        foreach (var subdir in subdirs)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var di = new DirectoryInfo(subdir);
                if ((di.Attributes & FileAttributes.System) != 0)
                    continue;

                Walk(subdir, result, progress, ct);
            }
            catch (UnauthorizedAccessException) { }
            catch (PathTooLongException) { }
            catch (IOException) { }
        }
    }

    private static FileEntry? CreateEntry(string path)
    {
        var fi = new FileInfo(path);
        if (!fi.Exists)
            return null;

        if ((fi.Attributes & FileAttributes.System) != 0)
            return null;

        string ext = fi.Extension.ToLowerInvariant();
        string category = DetectCategory(ext);
        string? preview = null;

        if (category == "Text" && fi.Length > 0 && fi.Length <= MaxTextReadSizeBytes)
        {
            try
            {
                using var sr = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: PreviewCharsLimit);
                char[] buffer = new char[PreviewCharsLimit];
                int read = sr.Read(buffer, 0, buffer.Length);
                if (read > 0)
                    preview = new string(buffer, 0, read);
            }
            catch (UnauthorizedAccessException) { }
            catch (PathTooLongException) { }
            catch (IOException) { }
        }

        return new FileEntry
        {
            FullPath = fi.FullName,
            Name = fi.Name,
            Extension = ext,
            SizeBytes = fi.Length,
            Created = fi.CreationTime,
            Modified = fi.LastWriteTime,
            ContentPreview = preview,
            Category = category
        };
    }

    public static string DetectCategory(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return "Other";

        if (ImageExtensions.Contains(extension)) return "Image";
        if (AudioExtensions.Contains(extension)) return "Audio";
        if (VideoExtensions.Contains(extension)) return "Video";
        if (TextExtensions.Contains(extension)) return "Text";
        if (ArchiveExtensions.Contains(extension)) return "Archive";
        return "Other";
    }
}
