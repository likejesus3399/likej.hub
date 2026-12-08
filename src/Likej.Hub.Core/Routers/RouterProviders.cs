using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Routers;

public static class RouterProviders
{
    public const string DefaultId = "dlink-dir822";

    private static readonly IRouterProvider[] Registry =
    {
        new DlinkDir822Provider(),
        new OpenWrtProvider(),
    };

    public static IReadOnlyList<IRouterProvider> All => Registry;

    public static IRouterProvider Default => Registry[0];

    public static IRouterProvider Find(string? id) =>
        Registry.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? Default;

    public static IRouterProvider Resolve(RouterConfig config) => Find(config.Provider);
}
