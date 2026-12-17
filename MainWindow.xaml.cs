using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using FileIndexer.Models;
using FileIndexer.Services;

namespace FileIndexer;

public partial class MainWindow : Window
{
    private readonly FileScanner _scanner = new();
    private readonly SearchIndex _index = new();
    private readonly PreviewService _previewService = new();

    private CancellationTokenSource? _scanCts;
    private DispatcherTimer? _searchTimer;

    public MainWindow()
    {
        InitializeComponent();
        LoadCachedIndexOnStartup();
    }

    private void LoadCachedIndexOnStartup()
    {
        var cached = IndexCache.Load(IndexCache.DefaultCachePath);
        if (cached.Count > 0)
        {
            _index.Build(cached);
            IndexCountStatus.Content = $"Файлов в индексе: {_index.Count}";
            LastScanStatus.Content = $"Загружено из кэша ({IndexCache.DefaultCachePath})";
            RunSearch();
        }
    }

    private void AddFolderBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Выберите папку для индексации",
            Multiselect = true
        };

        if (dialog.ShowDialog() == true)
        {
            foreach (var folder in dialog.FolderNames)
            {
                if (!FoldersListBox.Items.Cast<string>().Contains(folder, StringComparer.OrdinalIgnoreCase))
                {
                    FoldersListBox.Items.Add(folder);
                }
            }
        }
    }

    private void ClearFoldersBtn_Click(object sender, RoutedEventArgs e)
    {
        FoldersListBox.Items.Clear();
    }

    private async void IndexBtn_Click(object sender, RoutedEventArgs e)
    {
        var folders = FoldersListBox.Items.Cast<string>().ToList();
        if (folders.Count == 0)
        {
            MessageBox.Show("Добавьте хотя бы одну папку для индексации.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _scanCts = new CancellationTokenSource();
        IndexBtn.IsEnabled = false;
        CancelBtn.IsEnabled = true;
        ScanProgressBar.IsIndeterminate = true;

        var progress = new Progress<string>(currentDir =>
        {
            CurrentPathText.Text = currentDir;
        });

        var sw = Stopwatch.StartNew();

        try
        {
            var entries = await _scanner.ScanAsync(folders, progress, _scanCts.Token);
            _index.Build(entries);

            await Task.Run(() => IndexCache.Save(IndexCache.DefaultCachePath, entries));

            sw.Stop();
            IndexCountStatus.Content = $"Файлов в индексе: {_index.Count}";
            LastScanStatus.Content = $"Последняя индексация: {DateTime.Now:T} ({sw.Elapsed.TotalSeconds:0.1} с)";
            CurrentPathText.Text = "Индексация завершена";

            RunSearch();
        }
        catch (OperationCanceledException)
        {
            CurrentPathText.Text = "Индексация отменена";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка индексации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            CurrentPathText.Text = "Ошибка при индексации";
        }
        finally
        {
            ScanProgressBar.IsIndeterminate = false;
            IndexBtn.IsEnabled = true;
            CancelBtn.IsEnabled = false;
            _scanCts?.Dispose();
            _scanCts = null;
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        _scanCts?.Cancel();
    }

    private void SearchInput_Changed(object sender, TextChangedEventArgs e)
    {
        _searchTimer?.Stop();
        _searchTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer?.Stop();
            RunSearch();
        };
        _searchTimer.Start();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        RunSearch();
    }

    private void RunSearch()
    {
        var sw = Stopwatch.StartNew();

        long? minBytes = null;
        if (double.TryParse(MinSizeKbBox.Text.Trim(), out var minKb) && minKb >= 0)
        {
            minBytes = (long)(minKb * 1024);
        }

        var selectedCategoryTag = (CategoryComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "All";
        var selectedSortTag = (SortComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Name";
        var sortField = Enum.TryParse<SortField>(selectedSortTag, out var parsedSort) ? parsedSort : SortField.Name;

        var filter = new SearchFilter
        {
            NameContains = NameSearchBox.Text,
            ContentContains = ContentSearchBox.Text,
            Category = selectedCategoryTag,
            Extension = ExtensionBox.Text,
            MinSizeBytes = minBytes,
            SortBy = sortField,
            SortDescending = DescCheckBox.IsChecked == true
        };

        var results = _index.Search(filter).ToList();
        ResultsGrid.ItemsSource = results;

        sw.Stop();
        SearchTimeStatus.Content = $"Время поиска: {sw.ElapsedMilliseconds} мс (найдено: {results.Count})";
    }

    private void ResultsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultsGrid.SelectedItem is not FileEntry entry)
        {
            PreviewHost.Content = new TextBlock
            {
                Text = "Выберите файл для просмотра превью",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return;
        }

        PreviewHost.Content = _previewService.GetPreview(entry);
    }

    private void ResultsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ResultsGrid.SelectedItem is not FileEntry entry) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = entry.FullPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось открыть файл: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
