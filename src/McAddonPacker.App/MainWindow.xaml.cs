using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Forms = System.Windows.Forms;
using McAddonPacker.Core;

namespace McAddonPacker.App;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<string> _selectedPaths = new();
    private readonly ObservableCollection<PackPreviewItem> _detectedPacks = new();
    private readonly AddonPacker _addonPacker = new();
    private readonly PackDetector _packDetector = new();
    private readonly string[] _startupPaths;
    private readonly bool _autoRun;
    private string? _lastOutputPath;
    private bool _isBusy;

    public MainWindow(IEnumerable<string>? startupPaths = null)
    {
        InitializeComponent();

        SelectedPathsListBox.ItemsSource = _selectedPaths;
        DetectedPacksListView.ItemsSource = _detectedPacks;

        _startupPaths = NormalizePaths(startupPaths).ToArray();
        _autoRun = _startupPaths.Length > 0;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_startupPaths.Length == 0)
        {
            SetStatus("Pick one or more folders to preview the packs that will go into the archive.");
            return;
        }

        ReplacePaths(_startupPaths);
        await StartPackingAsync(closeOnSuccess: true);
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select a BP folder, an RP folder, or a parent folder that contains them.",
            ShowNewFolderButton = false,
            UseDescriptionForTitle = true,
        };

        if (dialog.ShowDialog() != Forms.DialogResult.OK)
        {
            return;
        }

        AddPaths(new[] { dialog.SelectedPath });
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedPaths.Clear();
        _detectedPacks.Clear();
        _lastOutputPath = null;
        OpenOutputButton.IsEnabled = false;
        OutputPathTextBlock.Text = "No output file yet.";
        SetStatus("Choose one or more folders to begin.");
        PackButton.IsEnabled = false;
    }

    private async void PackButton_Click(object sender, RoutedEventArgs e)
    {
        await StartPackingAsync(closeOnSuccess: false);
    }

    private void OpenOutputButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastOutputPath) || !File.Exists(_lastOutputPath))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{_lastOutputPath}\"",
            UseShellExecute = true,
        });
    }

    private async Task StartPackingAsync(bool closeOnSuccess)
    {
        if (_isBusy)
        {
            return;
        }

        if (_selectedPaths.Count == 0)
        {
            System.Windows.MessageBox.Show(this, "Select at least one folder first.", "MCAddon Packer", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SetBusy(true);

        try
        {
            var result = await Task.Run(() => _addonPacker.Pack(_selectedPaths.ToArray()));

            RefreshPreview();
            _lastOutputPath = result.OutputPath;
            OutputPathTextBlock.Text = result.OutputPath;
            OpenOutputButton.IsEnabled = true;
            SetStatus($"Created {Path.GetFileName(result.OutputPath)} with {result.Packs.Count} pack(s).");

            if (!closeOnSuccess)
            {
                return;
            }

            System.Windows.MessageBox.Show(this, $"Created:\n{result.OutputPath}", "MCAddon Packer", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, isError: true);
            System.Windows.MessageBox.Show(this, ex.Message, "MCAddon Packer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void AddPaths(IEnumerable<string> paths)
    {
        foreach (var path in NormalizePaths(paths))
        {
            if (_selectedPaths.Any(existing => string.Equals(existing, path, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            _selectedPaths.Add(path);
        }

        RefreshPreview();
    }

    private void ReplacePaths(IEnumerable<string> paths)
    {
        _selectedPaths.Clear();

        foreach (var path in NormalizePaths(paths))
        {
            _selectedPaths.Add(path);
        }

        RefreshPreview();
    }

    private void RefreshPreview()
    {
        _detectedPacks.Clear();
        _lastOutputPath = null;
        OpenOutputButton.IsEnabled = false;

        if (_selectedPaths.Count == 0)
        {
            OutputPathTextBlock.Text = "No output file yet.";
            PackButton.IsEnabled = false;
            return;
        }

        try
        {
            var detection = _packDetector.Detect(_selectedPaths);

            foreach (var pack in detection.Packs)
            {
                _detectedPacks.Add(new PackPreviewItem(pack.DisplayName, pack.PackType.ToDisplayString(), pack.FolderPath));
            }

            OutputPathTextBlock.Text = detection.SuggestedOutputPath;
            SetStatus($"Detected {detection.Packs.Count} pack(s) ready for archiving.");
            PackButton.IsEnabled = !_isBusy;
        }
        catch (Exception ex)
        {
            OutputPathTextBlock.Text = "No output file yet.";
            SetStatus(ex.Message, isError: true);
            PackButton.IsEnabled = false;
        }
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        BrowseButton.IsEnabled = !isBusy;
        ClearButton.IsEnabled = !isBusy;
        PackButton.IsEnabled = !isBusy && _detectedPacks.Count > 0;
        PackProgressBar.IsIndeterminate = isBusy;
        PackProgressBar.Value = isBusy ? 1 : 0;
    }

    private void SetStatus(string message, bool isError = false)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.Foreground = isError
            ? System.Windows.Media.Brushes.Firebrick
            : System.Windows.Media.Brushes.DarkSlateGray;
    }

    private static IEnumerable<string> NormalizePaths(IEnumerable<string>? paths)
    {
        if (paths is null)
        {
            yield break;
        }

        var distinctPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            var fullPath = Path.GetFullPath(path);

            if (!Directory.Exists(fullPath) || !distinctPaths.Add(fullPath))
            {
                continue;
            }

            yield return fullPath;
        }
    }

    private sealed record PackPreviewItem(string Name, string Type, string FolderPath);
}