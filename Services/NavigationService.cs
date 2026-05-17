using System;
using MyProjectBase.ViewModels;

namespace MyProjectBase.Services;

public class NavigationService
{
    public static readonly NavigationService Instance = new();

    private NavigationService() { }

    public Action<ViewModelBase>? Navigate { get; set; }
}
