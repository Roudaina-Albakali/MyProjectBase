using System;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace MyProjectBase.Models;

public class Product
{
    public Product() {}

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Price { get; set; } = 0.0;
    public string Description { get; set; } = string.Empty;
    public string Picture { get; set; } = string.Empty;

    [JsonIgnore]
    public Bitmap? PictureBitmap { get; set; }

    public void LoadBitmap()
    {
        if (string.IsNullOrWhiteSpace(Picture)) return;
        try
        {
            var uri = new Uri($"avares://MyProjectBase{Picture}");
            using var stream = AssetLoader.Open(uri);
            PictureBitmap = new Bitmap(stream);
        }
        catch (Exception ex) { Debug.WriteLine($"LoadBitmap failed for '{Picture}': {ex.Message}"); }
    }
}
