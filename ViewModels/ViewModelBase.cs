using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MyProjectBase.ViewModels;

public abstract class ViewModelBase : ObservableObject, IDisposable
{
    public virtual void Dispose() { }
}