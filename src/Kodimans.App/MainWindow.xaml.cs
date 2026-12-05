using System;
using System.Windows;

namespace Kodimans.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.CancelScan();
        base.OnClosed(e);
    }
}
