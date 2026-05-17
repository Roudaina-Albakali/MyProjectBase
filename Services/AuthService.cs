using MyProjectBase.Models;

namespace MyProjectBase.Services;

public class AuthService
{
    public static readonly AuthService Instance = new();
    private AuthService() { }

    public User? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser != null;
    public bool IsAdmin => CurrentUser?.Role == "admin";
    public string UserFileName => $"{CurrentUser?.Id ?? "default"}_products.json";

    public void Login(User user) => CurrentUser = user;

    public void Logout()
    {
        CurrentUser = null;
        MyGlobals.Instance.ProductsList.Clear();
    }
}
