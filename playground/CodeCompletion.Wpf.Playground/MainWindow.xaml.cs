using System.IO;
using System.Security;
using System.Windows;
using CodeCompletion.ViewModels;
using CodeCompletion.Wpf.Playground.Models;

namespace CodeCompletion.Wpf.Playground;

public partial class MainWindow : Window
{
    private static readonly string HistoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodeCompletion.Wpf.Playground", "history.txt");

    public MainWindow()
    {
        InitializeComponent();

        var vm = ViewModelFactory.Create(SampleData.Data);
        LoadHistory(vm);
        DataContext = vm;
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is ViewModel vm) SaveHistory(vm);
        base.OnClosed(e);
    }

    private static void LoadHistory(ViewModel viewModel)
    {
        if (!File.Exists(HistoryPath)) return;

        string history;
        try
        {
            history = File.ReadAllText(HistoryPath);
        }
        catch (FileNotFoundException)
        {
            return;
        }
        catch (DirectoryNotFoundException)
        {
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"履歴を読み込めませんでした。終了時に現在の履歴で上書きされる場合があります。\n{HistoryPath}\n{ex.Message}",
                "履歴の読み込みエラー", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        viewModel.History.AddHistory(history);
        viewModel.Completion.Reset("");
    }

    private static void SaveHistory(ViewModel viewModel)
    {
        try
        {
            var directory = Path.GetDirectoryName(HistoryPath)!;
            Directory.CreateDirectory(directory);
            var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
            var temporaryFileCreated = false;
            try
            {
                using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
                {
                    temporaryFileCreated = true;
                    using var writer = new StreamWriter(stream);
                    writer.Write(viewModel.History.ToString());
                }
                File.Move(temporaryPath, HistoryPath, true);
            }
            finally
            {
                if (temporaryFileCreated) File.Delete(temporaryPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"履歴を保存できませんでした。\n{HistoryPath}\n{ex.Message}",
                "履歴の保存エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
