using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Models;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class EditViewModel : ViewModelBase
{
    [ObservableProperty] private string _id = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _category = string.Empty;
    [ObservableProperty] private double _price;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _picture = string.Empty;

    [ObservableProperty] private string _nameError = string.Empty;
    [ObservableProperty] private string _categoryError = string.Empty;
    [ObservableProperty] private string _descriptionError = string.Empty;
    [ObservableProperty] private string _priceError = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;

    public List<string> Categories => MyGlobals.Instance.Categories;

    private readonly JSONServices _jsonService = new();

    public EditViewModel(string productId)
    {
        var product = MyGlobals.Instance.ProductsList.FirstOrDefault(p => p.Id == productId);
        if (product == null) return;

        Id = product.Id;
        Name = product.Name;
        Category = product.Category;
        Price = product.Price;
        Description = product.Description;
        Picture = product.Picture;
    }

    [RelayCommand]
    private async Task Save()
    {
        if (IsBusy) return;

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

        if (string.IsNullOrWhiteSpace(Category))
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

        if (hasError) return;

        IsBusy = true;
        var product = MyGlobals.Instance.ProductsList.FirstOrDefault(p => p.Id == Id);
        if (product != null)
        {
            product.Name = Name.Trim();
            product.Category = Category;
            product.Price = Price;
            product.Description = Description.Trim();
            product.Picture = Picture.Trim();
            product.LoadBitmap();
        }

        var (saved, error) = await _jsonService.SetProductsAsync(MyGlobals.Instance.ProductsList);
        IsBusy = false;

        if (!saved)
        {
            StatusMessage = $"Sauvegardé localement. {error}";
            return;
        }

        NavigationService.Instance.Navigate?.Invoke(new CollectionDetailsViewModel(Id));
    }

    [RelayCommand]
    private void Back()
    {
        NavigationService.Instance.Navigate?.Invoke(new CollectionDetailsViewModel(Id));
    }
}
