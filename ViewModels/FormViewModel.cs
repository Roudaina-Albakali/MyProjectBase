using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Models;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class FormViewModel : ViewModelBase
{
    [ObservableProperty] private string _id = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _selectedCategory = string.Empty;
    [ObservableProperty] private double _price;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _picture = string.Empty;
    [ObservableProperty] private string _scanStatus = "En attente du scanner...";

    [ObservableProperty] private string _idError = string.Empty;
    [ObservableProperty] private string _nameError = string.Empty;
    [ObservableProperty] private string _categoryError = string.Empty;
    [ObservableProperty] private string _descriptionError = string.Empty;
    [ObservableProperty] private string _priceError = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;

    public List<string> Categories => MyGlobals.Instance.Categories;

    private readonly JSONServices _jsonService = new();
    private readonly DeviceOrientationService _scanner = new();

    public FormViewModel()
    {
        _scanner.SerialBuffer.Changed += (s, e) =>
        {
            if (_scanner.SerialBuffer.Count > 0)
                Id = _scanner.SerialBuffer.Dequeue()?.ToString() ?? string.Empty;
        };
    }

    [RelayCommand]
    private void ToggleScanner()
    {
        ScanStatus = _scanner.OpenPort();
    }

    [RelayCommand]
    private async Task AddProduct()
    {
        if (IsBusy) return;

        IdError = string.Empty;
        NameError = string.Empty;
        CategoryError = string.Empty;
        DescriptionError = string.Empty;
        PriceError = string.Empty;
        StatusMessage = string.Empty;

        var hasError = false;

        if (string.IsNullOrWhiteSpace(Name))
        {
            NameError = "Le nom est obligatoire.";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(SelectedCategory))
        {
            CategoryError = "La catégorie est obligatoire.";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(Description))
        {
            DescriptionError = "La description est obligatoire.";
            hasError = true;
        }

        if (Price < 0)
        {
            PriceError = "Le prix ne peut pas être négatif.";
            hasError = true;
        }

        if (!string.IsNullOrWhiteSpace(Id) && MyGlobals.Instance.ProductsList.Any(p => p.Id == Id))
        {
            IdError = "Cet ID existe déjà dans la collection.";
            hasError = true;
        }

        if (hasError) return;

        var finalId = string.IsNullOrWhiteSpace(Id)
            ? Guid.NewGuid().ToString()
            : Id.Trim();

        IsBusy = true;
        var product = new Product
        {
            Id = finalId,
            Name = Name.Trim(),
            Category = SelectedCategory,
            Price = Price,
            Description = Description.Trim(),
            Picture = Picture.Trim()
        };
        product.LoadBitmap();

        MyGlobals.Instance.ProductsList.Add(product);
        var (saved, error) = await _jsonService.SetProductsAsync(MyGlobals.Instance.ProductsList);
        IsBusy = false;

        if (!saved)
        {
            StatusMessage = $"Produit ajouté localement. {error}";
            return;
        }

        Back();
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
