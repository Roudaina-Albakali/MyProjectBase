using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Models;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class ProductListViewModel : ViewModelBase
{
    public ObservableCollection<Product> MyObservableProducts { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _scanStatus = "Scanner inactif";

    private readonly JSONServices _jsonService = new();
    private readonly DeviceOrientationService _scanner = new();

    public ProductListViewModel()
    {
        _scanner.SerialBuffer.Changed += (s, e) =>
        {
            if (_scanner.SerialBuffer.Count > 0)
            {
                SearchText = _scanner.SerialBuffer.Dequeue()?.ToString() ?? string.Empty;
                Search();
            }
        };

        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        IsBusy = true;
        try
        {
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Erreur inattendue : {ex.Message}";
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
                var (csvProducts, _) = csv.LoadFromEmbedded();
                if (csvProducts.Count > 0)
                {
                    foreach (var p in csvProducts)
                        MyGlobals.Instance.ProductsList.Add(p);
                }
                else
                {
                    StatusMessage = netError;
                }
            }
        }

        RefreshList();
    }

    private void RefreshList()
    {
        MyObservableProducts.Clear();
        foreach (var p in MyGlobals.Instance.ProductsList)
            MyObservableProducts.Add(p);
    }

    [RelayCommand]
    private void Search()
    {
        MyObservableProducts.Clear();
        var filtered = string.IsNullOrWhiteSpace(SearchText)
            ? MyGlobals.Instance.ProductsList
            : MyGlobals.Instance.ProductsList.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.Id.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var p in filtered)
            MyObservableProducts.Add(p);
    }

    [RelayCommand]
    private void ToggleScanner()
    {
        ScanStatus = _scanner.OpenPort();
    }

    [RelayCommand]
    private void GoToDetails(Product product)
    {
        NavigationService.Instance.Navigate?.Invoke(new CollectionDetailsViewModel(product.Id));
    }

    [RelayCommand]
    private void Back()
    {
        _scanner.ClosePort();
        NavigationService.Instance.Navigate?.Invoke(new CollectionViewModel());
    }

    public override void Dispose()
    {
        _scanner.ClosePort();
        base.Dispose();
    }
}
