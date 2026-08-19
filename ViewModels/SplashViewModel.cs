using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class SplashViewModel : ObservableObject
{
    private readonly AuthService _auth;
    private bool _started;

    [ObservableProperty]
    public partial bool IsPreparing { get; set; }

    public SplashViewModel(AuthService auth)
    {
        _auth = auth;
    }

    public async Task StartAsync()
    {
        if (_started)
            return;

        _started = true;
        await Task.Delay(900);
        IsPreparing = true;
        await Task.Delay(1100);

        await Task.Run(_auth.Restore);
        var route = _auth.IsLoggedIn ? _auth.LoggedInRoute : "//login";
        await Shell.Current.GoToAsync(route);
    }
}
