using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private ViewModelBase _currentPage;

    public bool ShowSidebar => CurrentPage is not WelcomeViewModel;

    public bool IsAdmin => AuthService.Instance.IsAdmin;
    public string CurrentUsername => AuthService.Instance.CurrentUser?.Username ?? string.Empty;

    public MainWindowViewModel()
    {
        NavigationService.Instance.Navigate = vm =>
        {
            CurrentPage = vm;
        };
        CurrentPage = new WelcomeViewModel();
    }

    partial void OnCurrentPageChanging(ViewModelBase? oldValue, ViewModelBase newValue)
    {
        oldValue?.Dispose();
    }

    partial void OnCurrentPageChanged(ViewModelBase value)
    {
        OnPropertyChanged(nameof(ShowSidebar));
        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(CurrentUsername));
    }

    [RelayCommand]
    private void GoToCollection()
    {
        CurrentPage = new CollectionViewModel();
    }

    [RelayCommand]
    private void GoToForm()
    {
        CurrentPage = new FormViewModel();
    }

    [RelayCommand]
    private void GoToAdmin()
    {
        if (AuthService.Instance.IsAdmin)
            CurrentPage = new AdminViewModel();
    }

    [RelayCommand]
    private void Logout()
    {
        AuthService.Instance.Logout();
        CurrentPage = new WelcomeViewModel();
    }
}
