using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using MyProjectBase.Models;

namespace MyProjectBase.Services;

public class JSONServices
{
    private static readonly HttpClient _httpClient = new();
    private const string BaseUrl = "http://185.157.245.38:8080/json";

    private static string FileName => AuthService.Instance.UserFileName;

    public async Task<(List<Product> Products, string? Error)> GetProductsAsync()
    {
        var url = $"{BaseUrl}?FileName={FileName}";
        try
        {
            using var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return (new(), $"Erreur serveur ({(int)response.StatusCode}).");

            await using var stream = await response.Content.ReadAsStreamAsync();
            List<Product>? products;
            try
            {
                products = await JsonSerializer.DeserializeAsync<List<Product>>(stream);
            }
            catch (JsonException)
            {
                return (new(), "Le fichier JSON distant est corrompu ou invalide.");
            }

            if (products == null)
                return (new(), "Le fichier JSON distant est vide.");

            foreach (var p in products)
                p.LoadBitmap();

            return (products, null);
        }
        catch (HttpRequestException)
        {
            return (new(), "Aucune connexion réseau disponible.");
        }
        catch (TaskCanceledException)
        {
            return (new(), "La connexion au serveur a expiré.");
        }
    }

    public async Task<(bool Success, string? Error)> SetProductsAsync(List<Product> products)
    {
        try
        {
            using var memoryStream = new MemoryStream();
            await JsonSerializer.SerializeAsync(memoryStream, products);
            memoryStream.Position = 0;

            var fileContent = new StreamContent(memoryStream)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
            };

            using var content = new MultipartFormDataContent
            {
                { fileContent, "file", FileName }
            };

            using var response = await _httpClient.PostAsync(BaseUrl, content);
            if (!response.IsSuccessStatusCode)
                return (false, $"Erreur serveur ({(int)response.StatusCode}).");

            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, "Aucune connexion réseau disponible.");
        }
        catch (TaskCanceledException)
        {
            return (false, "La connexion au serveur a expiré.");
        }
    }
}
