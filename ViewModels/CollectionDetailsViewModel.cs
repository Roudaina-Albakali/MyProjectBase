using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Models;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class CollectionDetailsViewModel : ViewModelBase
{
    public Product MyProduct { get; }

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;

    private readonly JSONServices _jsonService = new();

    public CollectionDetailsViewModel(string productId)
    {
        MyProduct = MyGlobals.Instance.ProductsList.FirstOrDefault(p => p.Id == productId) ?? new Product();
    }

    [RelayCommand]
    private void Edit()
    {
        NavigationService.Instance.Navigate?.Invoke(new EditViewModel(MyProduct.Id));
    }

    [RelayCommand]
    private async Task Delete()
    {
        var confirmed = await DialogService.Instance.ShowConfirmAsync(
            "Voulez-vous vraiment supprimer ce produit ?");

        if (!confirmed) return;

        IsBusy = true;
        StatusMessage = string.Empty;

        var product = MyGlobals.Instance.ProductsList.FirstOrDefault(p => p.Id == MyProduct.Id);
        if (product != null)
        {
            MyGlobals.Instance.ProductsList.Remove(product);
            var (saved, error) = await _jsonService.SetProductsAsync(MyGlobals.Instance.ProductsList);

            if (!saved)
            {
                StatusMessage = error ?? "Produit supprimé localement, erreur de synchronisation.";
                IsBusy = false;
                return;
            }
        }

        IsBusy = false;
        NavigationService.Instance.Navigate?.Invoke(new ProductListViewModel());
    }

    [RelayCommand]
    private void Back()
    {
        NavigationService.Instance.Navigate?.Invoke(new ProductListViewModel());
    }
}
