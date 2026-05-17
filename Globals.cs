using System.Collections.Generic;
using MyProjectBase.Models;

namespace MyProjectBase;

public class MyGlobals
{
    public static readonly MyGlobals Instance = new();
    private MyGlobals() { }

    public List<Product> ProductsList { get; } = new();

    public List<string> Categories { get; } = new()
    {
        "Légumes", "Fruits", "Boissons", "Laitier", "Épicerie", "Bio", "Autre"
    };
}
