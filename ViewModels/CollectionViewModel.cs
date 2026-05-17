using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MyProjectBase.Models;
using MyProjectBase.Services;
using SkiaSharp;

namespace MyProjectBase.ViewModels;

public partial class CollectionViewModel : ViewModelBase
{
    public ObservableCollection<Product> PreviewProducts { get; } = new();
    public ISeries[] Series { get; private set; } = [];

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _statusIsError;

    public bool ShowSuccess => !StatusIsError && !string.IsNullOrEmpty(StatusMessage);
    public bool ShowError => StatusIsError && !string.IsNullOrEmpty(StatusMessage);

    private readonly JSONServices _jsonService = new();

    public CollectionViewModel()
    {
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        IsBusy = true;
        StatusMessage = string.Empty;
        try
        {
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            ShowStatus($"Erreur inattendue : {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadDataAsync()
    {
        if (MyGlobals.Instance.ProductsList.Count == 0)
        {
            var (serverProducts, netError) = await _jsonService.GetProductsAsync();
            if (netError == null)
            {
                foreach (var p in serverProducts)
                    MyGlobals.Instance.ProductsList.Add(p);
            }
            else
            {
                var csv = new CsvServices();
                var (csvProducts, csvError) = csv.LoadFromEmbedded();
                if (csvProducts.Count > 0)
                {
                    foreach (var p in csvProducts)
                        MyGlobals.Instance.ProductsList.Add(p);
                    if (csvError != null)
                        ShowStatus(csvError, isError: false);
                }
                else
                {
                    ShowStatus(netError, isError: true);
                    return;
                }
            }
        }

        RefreshPreview();
        BuildChart();
    }

    private void RefreshPreview()
    {
        PreviewProducts.Clear();
        foreach (var p in MyGlobals.Instance.ProductsList.Take(6))
            PreviewProducts.Add(p);
    }

    private void BuildChart()
    {
        var grouped = MyGlobals.Instance.ProductsList
            .GroupBy(p => string.IsNullOrWhiteSpace(p.Category) ? "Autre" : p.Category)
            .Select(g => new PieSeries<int>
            {
                Name = g.Key,
                Values = new[] { g.Count() },
                DataLabelsPaint = new SolidColorPaint(SKColors.White),
                DataLabelsSize = 14
            })
            .ToArray<ISeries>();

        Series = grouped.Length > 0 ? grouped : new ISeries[]
        {
            new PieSeries<int> { Name = "Aucun produit", Values = new[] { 1 } }
        };
        OnPropertyChanged(nameof(Series));
    }

    private void ShowStatus(string message, bool isError = false)
    {
        StatusIsError = isError;
        StatusMessage = message;
        OnPropertyChanged(nameof(ShowSuccess));
        OnPropertyChanged(nameof(ShowError));
    }

    [RelayCommand]
    private void GoToDetails(Product product)
    {
        NavigationService.Instance.Navigate?.Invoke(new CollectionDetailsViewModel(product.Id));
    }

    [RelayCommand]
    private void GoToForm()
    {
        NavigationService.Instance.Navigate?.Invoke(new FormViewModel());
    }

    [RelayCommand]
    private void GoToList()
    {
        NavigationService.Instance.Navigate?.Invoke(new ProductListViewModel());
    }

    [RelayCommand]
    private async Task ImportCsv()
    {
        if (IsBusy) return;

        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? Avalonia.Controls.TopLevel.GetTopLevel(desktop.MainWindow)
            : null;

        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(
            new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Sélectionnez un fichier CSV",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new Avalonia.Platform.Storage.FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } }
                }
            });

        if (files.Count == 0) return;

        IsBusy = true;
        StatusMessage = string.Empty;

        var csv = new CsvServices();
        var (imported, csvError) = await csv.LoadDataAsync(files[0]);

        if (imported.Count == 0)
        {
            ShowStatus(csvError ?? "Aucun produit importé. Vérifiez le fichier CSV.", isError: true);
            IsBusy = false;
            return;
        }

        MyGlobals.Instance.ProductsList.Clear();
        foreach (var p in imported)
            MyGlobals.Instance.ProductsList.Add(p);

        var (saved, saveError) = await _jsonService.SetProductsAsync(MyGlobals.Instance.ProductsList);
        RefreshPreview();
        BuildChart();
        IsBusy = false;

        if (saved)
        {
            var msg = $"{imported.Count} produit(s) importé(s) et sauvegardé(s) avec succès.";
            if (csvError != null) msg += $" ({csvError})";
            ShowStatus(msg);
        }
        else
        {
            ShowStatus($"{imported.Count} produit(s) importé(s) localement. {saveError}", isError: true);
        }
    }

    [RelayCommand]
    private async Task ExportCsv()
    {
        if (IsBusy) return;

        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? Avalonia.Controls.TopLevel.GetTopLevel(desktop.MainWindow)
            : null;

        if (topLevel == null) return;

        IsBusy = true;
        StatusMessage = string.Empty;

        var allColumns = new System.Collections.Generic.List<string>
            { "Id", "Name", "Category", "Price", "Description", "Picture" };

        var selectedColumns = await DialogService.Instance.ShowColumnSelectorAsync(allColumns);
        if (selectedColumns == null || selectedColumns.Count == 0)
        {
            IsBusy = false;
            return;
        }

        try
        {
            var csv = new CsvServices();
            await csv.SaveDataAsync(MyGlobals.Instance.ProductsList, selectedColumns, topLevel.StorageProvider);
            ShowStatus("Export CSV terminé avec succès.");
        }
        catch (Exception ex)
        {
            ShowStatus($"Erreur lors de l'export : {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
