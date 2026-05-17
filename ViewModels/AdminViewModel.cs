using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyProjectBase.Models;
using MyProjectBase.Services;

namespace MyProjectBase.ViewModels;

public class UserDisplayItem
{
    public User User { get; }
    public bool CanDelete { get; }

    public UserDisplayItem(User user, string currentUserId)
    {
        User = user;
        CanDelete = user.Id != currentUserId;
    }
}

public partial class AdminViewModel : ViewModelBase
{
    public ObservableCollection<UserDisplayItem> UserItems { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _statusIsError;

    public bool ShowSuccess => !StatusIsError && !string.IsNullOrEmpty(StatusMessage);
    public bool ShowError => StatusIsError && !string.IsNullOrEmpty(StatusMessage);

    // Formulaire création
    [ObservableProperty] private string _newEmail = string.Empty;
    [ObservableProperty] private string _newFirstName = string.Empty;
    [ObservableProperty] private string _newLastName = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private string _newRole = "user";

    [ObservableProperty] private string _newEmailError = string.Empty;
    [ObservableProperty] private string _newPasswordError = string.Empty;

    // Formulaire modification
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _editUserId = string.Empty;
    [ObservableProperty] private string _editUsername = string.Empty;
    [ObservableProperty] private string _editFirstName = string.Empty;
    [ObservableProperty] private string _editLastName = string.Empty;
    [ObservableProperty] private string _editEmail = string.Empty;
    [ObservableProperty] private string _editRole = "user";
    [ObservableProperty] private string _editPassword = string.Empty;
    [ObservableProperty] private string _editEmailError = string.Empty;
    [ObservableProperty] private string _editPasswordError = string.Empty;

    public string[] Roles { get; } = ["user", "admin"];

    private string CurrentUserId => AuthService.Instance.CurrentUser?.Id ?? string.Empty;

    public AdminViewModel()
    {
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var (users, error) = await UserService.Instance.GetAllUsersAsync();
            UserItems.Clear();
            foreach (var u in users)
                UserItems.Add(new UserDisplayItem(u, CurrentUserId));
            if (error != null) ShowStatus(error, isError: true);
        }
        catch (Exception ex)
        {
            ShowStatus($"Erreur : {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateUser()
    {
        if (IsBusy) return;
        NewEmailError = string.Empty;
        NewPasswordError = string.Empty;

        var hasError = false;

        if (string.IsNullOrWhiteSpace(NewEmail) || !NewEmail.Contains('@'))
        {
            NewEmailError = "Adresse e-mail invalide.";
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(NewPassword))
        {
            NewPasswordError = "Requis.";
            hasError = true;
        }
        else if (NewPassword.Length < 6)
        {
            NewPasswordError = "6 caractères minimum.";
            hasError = true;
        }

        if (hasError) return;

        IsBusy = true;
        var (success, error) = await UserService.Instance.RegisterAsync(
            NewEmail, NewFirstName, NewLastName, NewPassword, NewRole);
        IsBusy = false;

        if (!success)
        {
            NewEmailError = error ?? "Erreur création utilisateur.";
            return;
        }

        NewEmail = string.Empty;
        NewFirstName = string.Empty;
        NewLastName = string.Empty;
        NewPassword = string.Empty;
        NewRole = "user";

        ShowStatus("Utilisateur créé avec succès.");
        InitializeAsync();
    }

    [RelayCommand]
    private void StartEdit(UserDisplayItem item)
    {
        EditUserId = item.User.Id;
        EditUsername = item.User.Username;
        EditFirstName = item.User.FirstName;
        EditLastName = item.User.LastName;
        EditEmail = item.User.Email;
        EditRole = item.User.Role;
        EditPassword = string.Empty;
        EditEmailError = string.Empty;
        EditPasswordError = string.Empty;
        IsEditing = true;
    }

    [RelayCommand]
    private async Task SaveEdit()
    {
        if (IsBusy) return;
        EditEmailError = string.Empty;
        EditPasswordError = string.Empty;

        var hasError = false;

        if (string.IsNullOrWhiteSpace(EditEmail) || !EditEmail.Contains('@'))
        {
            EditEmailError = "L'adresse email est obligatoire et doit être valide.";
            hasError = true;
        }

        if (!string.IsNullOrWhiteSpace(EditPassword) && EditPassword.Length < 6)
        {
            EditPasswordError = "Le nouveau mot de passe doit contenir au moins 6 caractères.";
            hasError = true;
        }

        if (hasError) return;

        var existing = UserItems.FirstOrDefault(i => i.User.Id == EditUserId)?.User;
        if (existing == null) return;

        var updated = new User
        {
            Id = EditUserId,
            Username = existing.Username,
            FirstName = EditFirstName.Trim(),
            LastName = EditLastName.Trim(),
            Email = EditEmail.Trim(),
            Role = EditRole,
            PasswordHash = string.IsNullOrWhiteSpace(EditPassword)
                ? existing.PasswordHash
                : UserService.HashPassword(EditPassword)
        };

        IsBusy = true;
        var (success, error) = await UserService.Instance.UpdateUserAsync(updated);
        IsBusy = false;

        if (!success)
        {
            EditEmailError = error ?? "Erreur lors de la modification.";
            return;
        }

        IsEditing = false;
        ShowStatus($"Utilisateur '{updated.Username}' modifié avec succès.");
        InitializeAsync();
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
        EditEmailError = string.Empty;
        EditPasswordError = string.Empty;
    }

    [RelayCommand]
    private async Task DeleteUser(UserDisplayItem item)
    {
        if (IsBusy) return;
        var confirmed = await DialogService.Instance.ShowConfirmAsync(
            $"Supprimer l'utilisateur '{item.User.Username}' ?");
        if (!confirmed) return;

        IsBusy = true;
        var (success, error) = await UserService.Instance.DeleteUserAsync(item.User.Id);
        IsBusy = false;

        if (success)
        {
            UserItems.Remove(item);
            ShowStatus($"Utilisateur '{item.User.Username}' supprimé.");
        }
        else
        {
            ShowStatus(error ?? "Erreur lors de la suppression.", isError: true);
        }
    }

    private void ShowStatus(string message, bool isError = false)
    {
        StatusIsError = isError;
        StatusMessage = message;
        OnPropertyChanged(nameof(ShowSuccess));
        OnPropertyChanged(nameof(ShowError));
    }

    [RelayCommand]
    private void Back()
    {
        NavigationService.Instance.Navigate?.Invoke(new CollectionViewModel());
    }
}
