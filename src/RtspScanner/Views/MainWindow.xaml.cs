using System.Windows;
using RtspScanner.ViewModels;

namespace RtspScanner.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Preview.Initialize();
    }
}
