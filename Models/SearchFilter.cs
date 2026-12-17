namespace FileIndexer.Models;

public enum SortField
{
    Name,
    Size,
    Modified
}

public class SearchFilter
{
    public string? NameContains { get; set; }
    public string? ContentContains { get; set; }
    public string? Extension { get; set; }
    public long? MinSizeBytes { get; set; }
    public long? MaxSizeBytes { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? Category { get; set; }
    public SortField SortBy { get; set; } = SortField.Name;
    public bool SortDescending { get; set; }
}
