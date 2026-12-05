using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace MojaMesara.UI.Layout;

public partial class MainLayout : IDisposable
{
    private bool _menuOpen;

    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private TimeProvider Time { get; set; } = null!;

    private string MenuExpanded => _menuOpen ? "true" : "false";

    private string MenuLabel => _menuOpen ? "Zatvori meni" : "Otvori meni";

    private string NavClass => _menuOpen ? "site-nav open" : "site-nav";

    private int Year => Time.GetLocalNow().Year;

    public void Dispose()
    {
        Navigation.LocationChanged -= CloseMenuOnNavigation;
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized() => Navigation.LocationChanged += CloseMenuOnNavigation;

    private void ToggleMenu() => _menuOpen = !_menuOpen;

    private void CloseMenuOnNavigation(object? sender, LocationChangedEventArgs e)
    {
        if (_menuOpen)
        {
            _menuOpen = false;
            InvokeAsync(StateHasChanged);
        }
    }
}
