using System.Text.RegularExpressions;
using FileIndexer.Models;

namespace FileIndexer.Services;

public class SearchIndex
{
    private List<FileEntry> _all = [];
    private Dictionary<string, List<FileEntry>> _byExt = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, List<FileEntry>> _byWord = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _all.Count;

    public IReadOnlyList<FileEntry> AllEntries => _all;

    public void Build(IEnumerable<FileEntry> entries)
    {
        _all = entries?.ToList() ?? [];
        _byExt = new Dictionary<string, List<FileEntry>>(StringComparer.OrdinalIgnoreCase);
        _byWord = new Dictionary<string, List<FileEntry>>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in _all)
        {
            var extKey = string.IsNullOrWhiteSpace(entry.Extension) ? "" : entry.Extension.ToLowerInvariant();
            if (!_byExt.TryGetValue(extKey, out var extList))
            {
                extList = [];
                _byExt[extKey] = extList;
            }
            extList.Add(entry);

            var words = ExtractWords(entry.Name);
            foreach (var word in words)
            {
                if (!_byWord.TryGetValue(word, out var wordList))
                {
                    wordList = [];
                    _byWord[word] = wordList;
                }
                if (!wordList.Contains(entry))
                    wordList.Add(entry);
            }
        }
    }

    public IEnumerable<FileEntry> Search(SearchFilter filter)
    {
        IEnumerable<FileEntry> candidates = _all;

        if (!string.IsNullOrWhiteSpace(filter.Extension))
        {
            var normExt = filter.Extension.Trim();
            if (!normExt.StartsWith('.'))
                normExt = "." + normExt;

            candidates = _byExt.TryGetValue(normExt, out var byExtList)
                ? byExtList
                : [];
        }

        var query = candidates.Where(entry =>
        {
            if (!string.IsNullOrWhiteSpace(filter.Category) &&
                !string.Equals(filter.Category, "All", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(entry.Category, filter.Category, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(filter.NameContains))
            {
                if (!entry.Name.Contains(filter.NameContains.Trim(), StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(filter.ContentContains))
            {
                if (string.IsNullOrEmpty(entry.ContentPreview) ||
                    !entry.ContentPreview.Contains(filter.ContentContains.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (filter.MinSizeBytes.HasValue && entry.SizeBytes < filter.MinSizeBytes.Value)
                return false;

            if (filter.MaxSizeBytes.HasValue && entry.SizeBytes > filter.MaxSizeBytes.Value)
                return false;

            if (filter.DateFrom.HasValue && entry.Modified < filter.DateFrom.Value)
                return false;

            if (filter.DateTo.HasValue && entry.Modified > filter.DateTo.Value)
                return false;

            return true;
        });

        query = (filter.SortBy, filter.SortDescending) switch
        {
            (SortField.Size, false) => query.OrderBy(e => e.SizeBytes),
            (SortField.Size, true) => query.OrderByDescending(e => e.SizeBytes),
            (SortField.Modified, false) => query.OrderBy(e => e.Modified),
            (SortField.Modified, true) => query.OrderByDescending(e => e.Modified),
            (SortField.Name, true) => query.OrderByDescending(e => e.Name, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
        };

        return query;
    }

    private static HashSet<string> ExtractWords(string fileName)
    {
        var matches = Regex.Matches(fileName.ToLowerInvariant(), @"[\p{L}\p{N}_-]+");
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in matches)
        {
            if (!string.IsNullOrWhiteSpace(m.Value))
                set.Add(m.Value);
        }
        return set;
    }
}
