using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;

namespace MyProjectBase.Services;

public class DialogService
{
    public static readonly DialogService Instance = new();
    private DialogService() { }

    public async Task<List<string>?> ShowColumnSelectorAsync(List<string> columns)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || desktop.MainWindow == null)
            return null;

        List<string>? result = null;

        var dialog = new Window
        {
            Title = "Sélectionner les colonnes à exporter",
            Width = 360,
            Height = 420,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Background = Brushes.White
        };

        var checkBoxes = columns.Select(col => new CheckBox
        {
            Content = col,
            IsChecked = true,
            Margin = new Thickness(0, 4, 0, 4),
            FontSize = 14
        }).ToList();

        var checkPanel = new StackPanel { Margin = new Thickness(20, 10, 20, 0) };
        foreach (var cb in checkBoxes)
            checkPanel.Children.Add(cb);

        var confirmBtn = new Button
        {
            Content = "Exporter",
            Width = 120,
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };

        var cancelBtn = new Button
        {
            Content = "Annuler",
            Width = 120,
            Background = new SolidColorBrush(Color.Parse("#757575")),
            Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };

        confirmBtn.Click += (_, _) =>
        {
            result = checkBoxes
                .Where(cb => cb.IsChecked == true)
                .Select(cb => cb.Content?.ToString() ?? string.Empty)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();
            dialog.Close();
        };
        cancelBtn.Click += (_, _) => { dialog.Close(); };

        var btnRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 16, 0, 0)
        };
        btnRow.Children.Add(confirmBtn);
        btnRow.Children.Add(cancelBtn);

        var title = new TextBlock
        {
            Text = "Colonnes à inclure dans le CSV :",
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(20, 16, 20, 0)
        };

        var root = new StackPanel();
        root.Children.Add(title);
        root.Children.Add(checkPanel);
        root.Children.Add(btnRow);

        dialog.Content = root;

        await dialog.ShowDialog(desktop.MainWindow);
        return result;
    }


    public async Task<bool> ShowConfirmAsync(string message)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || desktop.MainWindow == null)
            return false;

        var result = false;

        var dialog = new Window
        {
            Title = "Confirmation",
            Width = 380,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Background = Brushes.White
        };

        var msgBlock = new TextBlock
        {
            Text = message,
            FontSize = 15,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 0, 20, 0)
        };

        var yesBtn = new Button
        {
            Content = "Oui",
            Width = 100,
            Background = new SolidColorBrush(Color.Parse("#D32F2F")),
            Foreground = Brushes.White,
            Margin = new Thickness(0, 0, 12, 0),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };

        var noBtn = new Button
        {
            Content = "Non",
            Width = 100,
            Background = new SolidColorBrush(Color.Parse("#388E3C")),
            Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };

        yesBtn.Click += (_, _) => { result = true; dialog.Close(); };
        noBtn.Click += (_, _) => { result = false; dialog.Close(); };

        var btnRow = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 16, 0, 0)
        };
        btnRow.Children.Add(yesBtn);
        btnRow.Children.Add(noBtn);

        var stack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20)
        };
        stack.Children.Add(msgBlock);
        stack.Children.Add(btnRow);

        dialog.Content = stack;

        await dialog.ShowDialog(desktop.MainWindow);
        return result;
    }
}
