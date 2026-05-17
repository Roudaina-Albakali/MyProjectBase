using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Driver;
using MyProjectBase.Models;

namespace MyProjectBase.Services;

public class UserService
{
    public static readonly UserService Instance = new();

    private readonly IMongoCollection<User> _users;

    private UserService()
    {
        var settings = MongoClientSettings.FromConnectionString(
            "mongodb://Meeeee:IAmTheBest@185.157.245.38:443");
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        var client = new MongoClient(settings);
        var database = client.GetDatabase("FraisMartDB");
        _users = database.GetCollection<User>("users");
    }

    public async Task<(User? User, string? Error)> LoginAsync(string email, string password)
    {
        try
        {
            var hash = HashPassword(password);
            var normalizedEmail = email.Trim().ToLower();
            var user = await _users
                .Find(u => u.Email == normalizedEmail && u.PasswordHash == hash)
                .FirstOrDefaultAsync();

            return user == null
                ? (null, "Email ou mot de passe incorrect.")
                : (user, null);
        }
        catch (TimeoutException)
        {
            return (null, "Impossible de joindre le serveur. Vérifiez votre connexion.");
        }
        catch (Exception ex)
        {
            return (null, $"Erreur de connexion : {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(
        string email, string firstName, string lastName,
        string password, string role = "user")
    {
        try
        {
            var normalizedEmail = email.Trim().ToLower();
            var existing = await _users
                .Find(u => u.Email == normalizedEmail)
                .FirstOrDefaultAsync();

            if (existing != null)
                return (false, "Cette adresse e-mail est déjà utilisée.");

            var user = new User
            {
                Username = firstName.Trim(),
                Email = normalizedEmail,
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                PasswordHash = HashPassword(password),
                Role = role
            };

            await _users.InsertOneAsync(user);
            return (true, null);
        }
        catch (TimeoutException)
        {
            return (false, "Impossible de joindre le serveur.");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur création compte : {ex.Message}");
        }
    }

    public async Task<(List<User> Users, string? Error)> GetAllUsersAsync()
    {
        try
        {
            var users = await _users.Find(_ => true).ToListAsync();
            return (users, null);
        }
        catch (Exception ex)
        {
            return (new(), $"Erreur chargement utilisateurs : {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> DeleteUserAsync(string userId)
    {
        try
        {
            await _users.DeleteOneAsync(u => u.Id == userId);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur suppression : {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> UpdateUserAsync(User user)
    {
        try
        {
            await _users.ReplaceOneAsync(u => u.Id == user.Id, user);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur modification : {ex.Message}");
        }
    }

    public async Task SeedAdminIfEmptyAsync()
    {
        try
        {
            var count = await _users.CountDocumentsAsync(_ => true);
            if (count > 0) return;

            var admin = new User
            {
                Username = "admin",
                Email = "admin@fraismart.be",
                FirstName = "Admin",
                LastName = "FraisMart",
                PasswordHash = HashPassword("admin123"),
                Role = "admin"
            };
            await _users.InsertOneAsync(admin);
        }
        catch (Exception ex) { Debug.WriteLine($"SeedAdmin failed: {ex.Message}"); }
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(password + "FraisMart2026"));
        return Convert.ToHexString(bytes).ToLower();
    }
}
