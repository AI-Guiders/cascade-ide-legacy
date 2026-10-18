#nullable enable
using AIGuiders.Platform.CommandPlane;
using CascadeIDE.Features.Forge.Infrastructure;
using CideCatalogRouteEntry = CascadeIDE.Services.CatalogRouteEntry;
using CidePathRole = CascadeIDE.Services.CatalogPathRole;
using PlatformPathRole = AIGuiders.Platform.CommandPlane.CatalogPathRole;
using PlatformCatalogRouteEntry = AIGuiders.Platform.CommandPlane.CatalogRouteEntry;
using PlatformArgTailKind = AIGuiders.Platform.CommandPlane.CommandArgTailKind;

namespace CascadeIDE.Features.Chat;

/// <summary>CIDE + Forge overlay → platform <see cref="CommandCatalogIndex"/> (GUIDERS-ADR-0011).</summary>
internal static class SlashPlatformCatalog
{
    private static readonly Lazy<CommandCatalogIndex> Lazy = new(Build);

    internal static CommandCatalogIndex Instance => Lazy.Value;

    static CommandCatalogIndex Build()
    {
        var entries = new List<PlatformCatalogRouteEntry>();
        foreach (var route in IntentSlashCatalog.SlashRoutes.Values)
            entries.Add(ToPlatform(route));

        foreach (var route in ForgeSlashCatalogOverlay.AllRoutes)
            entries.Add(ToPlatform(route));

        return CommandCatalogIndex.FromEntries(entries);
    }

    static PlatformCatalogRouteEntry ToPlatform(CideCatalogRouteEntry route)
    {
        var path = IntentSlashCatalog.NormalizeSlashPath(route.SlashPath).TrimStart('/');
        var sem = route.SemanticFields;
        return new PlatformCatalogRouteEntry(
            path,
            route.CommandId,
            route.Help,
            ResolveArgTailKind(route),
            sem.Domain,
            sem.Object ?? "",
            sem.Intent ?? "",
            MapPathRole(sem.PathRole),
            route.Group);
    }

    static PlatformArgTailKind ResolveArgTailKind(CideCatalogRouteEntry route)
    {
        if (route.ArgTailKindExplicit is { } explicitKind)
            return MapArgTail(explicitKind);

        return MapArgTail(SlashRouteCatalogIndex.GetArgTailKind(route.SlashPath));
    }

    static PlatformPathRole MapPathRole(CidePathRole role) =>
        role == CidePathRole.Alias ? PlatformPathRole.Alias : PlatformPathRole.Canonical;

    static PlatformArgTailKind MapArgTail(CascadeIDE.Features.Chat.CommandArgTailKind kind) =>
        kind switch
        {
            CascadeIDE.Features.Chat.CommandArgTailKind.None => PlatformArgTailKind.None,
            CascadeIDE.Features.Chat.CommandArgTailKind.Required => PlatformArgTailKind.Required,
            _ => PlatformArgTailKind.Optional,
        };
}
