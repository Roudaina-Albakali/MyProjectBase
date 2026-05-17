using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public partial class WelcomeViewModel : ViewModelBase
{
    [ObservableProperty] private bool _isRegisterMode;
    [ObservableProperty] private bool _isBusy;

    // Connexion
    [ObservableProperty] private string _loginEmail = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _loginError = string.Empty;

    // Inscription
    [ObservableProperty] private string _regFirstName = string.Empty;
    [ObservableProperty] private string _regLastName = string.Empty;
    [ObservableProperty] private string _regEmail = string.Empty;
    [ObservableProperty] private string _regPassword = string.Empty;
    [ObservableProperty] private string _regConfirmPassword = string.Empty;
    [ObservableProperty] private string _regFirstNameError = string.Empty;
    [ObservableProperty] private string _regLastNameError = string.Empty;
    [ObservableProperty] private string _regEmailError = string.Empty;
    [ObservableProperty] private string _regPasswordError = string.Empty;
    [ObservableProperty] private string _regConfirmPasswordError = string.Empty;

    [RelayCommand]
    private void ShowLogin() => IsRegisterMode = false;

    [RelayCommand]
    private void ShowRegister() => IsRegisterMode = true;

    [RelayCommand]
    private async Task Login()
    {
        if (IsBusy) return;
        LoginError = string.Empty;

        if (string.IsNullOrWhiteSpace(LoginEmail) || string.IsNullOrWhiteSpace(Password))
        {
            LoginError = "Veuillez remplir tous les champs.";
            return;
        }

        IsBusy = true;
        var (user, error) = await UserService.Instance.LoginAsync(LoginEmail.Trim(), Password);
        IsBusy = false;

        if (user == null)
        {
            LoginError = error ?? "Erreur de connexion.";
            return;
        }

        AuthService.Instance.Login(user);
        MyGlobals.Instance.ProductsList.Clear();
        NavigationService.Instance.Navigate?.Invoke(new CollectionViewModel());
    }

    [RelayCommand]
    private async Task Register()
    {
        if (IsBusy) return;
        RegFirstNameError = string.Empty;
        RegLastNameError = string.Empty;
        RegEmailError = string.Empty;
        RegPasswordError = string.Empty;
        RegConfirmPasswordError = string.Empty;

        var hasError = false;

        if (string.IsNullOrWhiteSpace(RegFirstName))
        {
            RegFirstNameError = "Requis";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(RegLastName))
        {
            RegLastNameError = "Requis";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(RegEmail))
        {
            RegEmailError = "Requis";
            hasError = true;
        }
        else if (!RegEmail.Contains('@'))
        {
            RegEmailError = "Adresse e-mail invalide";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(RegPassword))
        {
            RegPasswordError = "Requis";
            hasError = true;
        }
        else if (RegPassword.Length < 6)
        {
            RegPasswordError = "6 caractères minimum";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(RegConfirmPassword))
        {
            RegConfirmPasswordError = "Requis";
            hasError = true;
        }
        else if (RegPassword != RegConfirmPassword)
        {
            RegConfirmPasswordError = "Les mots de passe ne correspondent pas";
            hasError = true;
        }

        if (hasError) return;

        IsBusy = true;
        var (success, error) = await UserService.Instance.RegisterAsync(
            RegEmail, RegFirstName, RegLastName, RegPassword);
        IsBusy = false;

        if (!success)
        {
            RegEmailError = error ?? "Erreur lors de la création du compte.";
            return;
        }

        LoginEmail = RegEmail;
        IsRegisterMode = false;
    }
}
