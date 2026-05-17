using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using MyProjectBase.Models;

namespace MyProjectBase.Services;

public class CsvServices
{
    public (List<Product> Products, string? Error) LoadFromEmbedded()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("Collection.csv"));

        if (resourceName == null)
            return (new(), "Ressource CSV introuvable.");

        try
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return ParseCsv(reader);
        }
        catch (Exception ex)
        {
            return (new(), $"Erreur de lecture CSV : {ex.Message}");
        }
    }

    public async Task<(List<Product> Products, string? Error)> LoadDataAsync(IStorageFile file)
    {
        try
        {
            await using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return ParseCsv(reader);
        }
        catch (Exception ex)
        {
            return (new(), $"Erreur de lecture CSV : {ex.Message}");
        }
    }

    private static (List<Product> Products, string? Error) ParseCsv(StreamReader reader)
    {
        var lines = new List<string>();
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (line != null) lines.Add(line);
        }

        if (lines.Count == 0)
            return (new(), "Le fichier CSV est vide.");

        var headers = lines[0].Split(';');
        if (headers.Length == 0)
            return (new(), "En-tête CSV invalide.");

        var properties = typeof(Product).GetProperties();
        var list = new List<Product>();
        var skipped = 0;

        for (var i = 1; i < lines.Count; i++)
        {
            var values = lines[i].Split(';');
            if (values.All(string.IsNullOrWhiteSpace))
                continue;

            var obj = new Product();
            var rowOk = true;

            for (var j = 0; j < headers.Length && j < values.Length; j++)
            {
                var prop = properties.FirstOrDefault(p =>
                    p.Name.Equals(headers[j].Trim(), StringComparison.OrdinalIgnoreCase));

                if (prop == null || string.IsNullOrWhiteSpace(values[j]))
                    continue;

                try
                {
                    var converted = Convert.ChangeType(
                        values[j].Trim(), prop.PropertyType,
                        System.Globalization.CultureInfo.InvariantCulture);
                    prop.SetValue(obj, converted);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"CSV parse error row {i} col {j}: {ex.Message}");
                    skipped++;
                    rowOk = false;
                    break;
                }
            }

            if (!rowOk) continue;

            if (string.IsNullOrWhiteSpace(obj.Id))
                obj.Id = Guid.NewGuid().ToString();

            obj.LoadBitmap();
            list.Add(obj);
        }

        var warning = skipped > 0
            ? $"{skipped} ligne(s) ignorée(s) (données invalides)."
            : null;

        return (list, warning);
    }

    public async Task SaveDataAsync(List<Product> products, List<string> selectedColumns,
        IStorageProvider storageProvider)
    {
        var properties = typeof(Product).GetProperties()
            .Where(p => selectedColumns.Contains(p.Name))
            .ToList();

        var csv = new StringBuilder();
        csv.AppendLine(string.Join(";", properties.Select(p => p.Name)));

        foreach (var product in products)
        {
            var values = properties.Select(p => p.GetValue(product)?.ToString() ?? string.Empty);
            csv.AppendLine(string.Join(";", values));
        }

        var file = await storageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "Enregistrer le fichier CSV",
                SuggestedFileName = "produits.csv",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } }
                }
            });

        if (file == null) return;

        try
        {
            await using var stream = await file.OpenWriteAsync();
            using var writer = new StreamWriter(stream, Encoding.UTF8);
            await writer.WriteAsync(csv.ToString());
        }
        catch (IOException ex)
        {
            throw new IOException($"Erreur lors de l'écriture du fichier : {ex.Message}", ex);
        }
    }
}
