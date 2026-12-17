using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FileIndexer.Models;

namespace FileIndexer.Services;

public class PreviewService
{
    public UIElement GetPreview(FileEntry entry)
    {
        if (!File.Exists(entry.FullPath))
        {
            return CreateInfoPanel("⚠️", entry, "Файл не найден на диске.");
        }

        return entry.Category switch
        {
            "Image" => CreateImagePreview(entry),
            "Text" => CreateTextPreview(entry),
            "Audio" => CreateAudioPreview(entry),
            "Video" => CreateVideoPreview(entry),
            _ => CreateInfoPanel(GetEmojiForCategory(entry.Category), entry, null)
        };
    }

    private UIElement CreateImagePreview(FileEntry entry)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(entry.FullPath, UriKind.Absolute);
            bitmap.DecodePixelWidth = 400;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            var image = new Image
            {
                Source = bitmap,
                Stretch = Stretch.Uniform,
                MaxHeight = 360,
                Margin = new Thickness(6)
            };

            return WrapWithOpenButton(image, entry.FullPath);
        }
        catch (Exception ex)
        {
            return CreateInfoPanel("🖼️", entry, $"Не удалось загрузить изображение: {ex.Message}");
        }
    }

    private UIElement CreateTextPreview(FileEntry entry)
    {
        string text;
        if (!string.IsNullOrEmpty(entry.ContentPreview))
        {
            var lines = entry.ContentPreview.Replace("\r\n", "\n").Split('\n').Take(100);
            text = string.Join(Environment.NewLine, lines);
        }
        else
        {
            try
            {
                text = string.Join(Environment.NewLine, File.ReadLines(entry.FullPath).Take(100));
            }
            catch (Exception ex)
            {
                text = $"Ошибка чтения файла: {ex.Message}";
            }
        }

        var box = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Margin = new Thickness(6)
        };

        return WrapWithOpenButton(box, entry.FullPath);
    }

    private UIElement CreateAudioPreview(FileEntry entry)
    {
        var player = new MediaPlayer();
        player.Open(new Uri(entry.FullPath, UriKind.Absolute));

        var playBtn = new Button { Content = "▶ Play", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
        var pauseBtn = new Button { Content = "⏸ Pause", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
        var stopBtn = new Button { Content = "⏹ Stop", Padding = new Thickness(10, 4, 10, 4) };

        playBtn.Click += (_, _) => player.Play();
        pauseBtn.Click += (_, _) => player.Pause();
        stopBtn.Click += (_, _) => player.Stop();

        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) };
        btnBar.Children.Add(playBtn);
        btnBar.Children.Add(pauseBtn);
        btnBar.Children.Add(stopBtn);

        var panel = new StackPanel { Margin = new Thickness(10) };
        panel.Children.Add(new TextBlock { Text = $"🎵 {entry.Name}", FontWeight = FontWeights.Bold, FontSize = 14 });
        panel.Children.Add(new TextBlock { Text = $"Размер: {entry.SizeHuman} | Изменён: {entry.Modified:g}", Margin = new Thickness(0, 4, 0, 0) });
        panel.Children.Add(btnBar);
        panel.Children.Add(CreateOpenInSystemButton(entry.FullPath));

        return panel;
    }

    private UIElement CreateVideoPreview(FileEntry entry)
    {
        var mediaElement = new MediaElement
        {
            Source = new Uri(entry.FullPath, UriKind.Absolute),
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Stop,
            Stretch = Stretch.Uniform,
            Height = 260,
            Margin = new Thickness(0, 0, 0, 8)
        };

        var playBtn = new Button { Content = "▶ Play", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
        var pauseBtn = new Button { Content = "⏸ Pause", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0) };
        var stopBtn = new Button { Content = "⏹ Stop", Padding = new Thickness(10, 4, 10, 4) };

        playBtn.Click += (_, _) => mediaElement.Play();
        pauseBtn.Click += (_, _) => mediaElement.Pause();
        stopBtn.Click += (_, _) => mediaElement.Stop();

        var btnBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        btnBar.Children.Add(playBtn);
        btnBar.Children.Add(pauseBtn);
        btnBar.Children.Add(stopBtn);

        var panel = new StackPanel { Margin = new Thickness(10) };
        panel.Children.Add(new TextBlock { Text = $"🎬 {entry.Name}", FontWeight = FontWeights.Bold, FontSize = 14, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(mediaElement);
        panel.Children.Add(btnBar);
        panel.Children.Add(CreateOpenInSystemButton(entry.FullPath));

        return panel;
    }

    private UIElement CreateInfoPanel(string icon, FileEntry entry, string? note)
    {
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = icon, FontSize = 42, Margin = new Thickness(0, 0, 0, 8) });
        panel.Children.Add(new TextBlock { Text = entry.Name, FontWeight = FontWeights.Bold, FontSize = 14, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = $"Путь: {entry.FullPath}", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Категория: {entry.Category} ({entry.Extension})", Margin = new Thickness(0, 2, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Размер: {entry.SizeHuman}", Margin = new Thickness(0, 2, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Создан: {entry.Created:g}", Margin = new Thickness(0, 2, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Изменён: {entry.Modified:g}", Margin = new Thickness(0, 2, 0, 8) });

        if (!string.IsNullOrWhiteSpace(note))
        {
            panel.Children.Add(new TextBlock { Text = note, Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        }

        panel.Children.Add(CreateOpenInSystemButton(entry.FullPath));
        return panel;
    }

    private UIElement WrapWithOpenButton(UIElement content, string fullPath)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        Grid.SetRow(content, 0);
        grid.Children.Add(content);

        var openBtn = CreateOpenInSystemButton(fullPath);
        openBtn.Margin = new Thickness(6, 4, 6, 6);
        Grid.SetRow(openBtn, 1);
        grid.Children.Add(openBtn);

        return grid;
    }

    private static Button CreateOpenInSystemButton(string fullPath)
    {
        var btn = new Button
        {
            Content = "Открыть в системе",
            Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        btn.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = fullPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть файл: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };

        return btn;
    }

    private static string GetEmojiForCategory(string category) => category switch
    {
        "Archive" => "🗜️",
        "Text" => "📄",
        "Image" => "🖼️",
        "Audio" => "🎵",
        "Video" => "🎬",
        _ => "📁"
    };
}
