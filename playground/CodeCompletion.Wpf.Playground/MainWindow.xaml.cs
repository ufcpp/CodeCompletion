using System.Windows;
using CodeCompletion.Wpf.Playground.Models;

namespace CodeCompletion.Wpf.Playground;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var vm = ViewModelFactory.Create(SampleData.Data);
        DataContext = vm;
    }
}
