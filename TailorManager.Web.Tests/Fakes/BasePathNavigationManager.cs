using Microsoft.AspNetCore.Components;

namespace TailorManager.Web.Tests;

// The website as it runs on GitHub Pages, under /TailorManager/. bUnit's own NavigationManager runs at the root,
// where "/login" and "login" end at the same address, so a test there can't tell them apart.
// An address outside the website throws, so the test shows where the page tried to go.
public class BasePathNavigationManager : NavigationManager
{
    public const string AppBaseUri = "http://localhost/TailorManager/";

    public BasePathNavigationManager()
    {
        Initialize(AppBaseUri, AppBaseUri);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
        var address = ToAbsoluteUri(uri).ToString();
        if (!address.StartsWith(AppBaseUri, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{address} is outside the website ({AppBaseUri}).");
        }
        Uri = address;
        NotifyLocationChanged(false);
    }
}
