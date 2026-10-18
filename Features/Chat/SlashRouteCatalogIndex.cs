#nullable enable

using CascadeIDE.Services;

namespace CascadeIDE.Features.Chat;

/// <summary>Индекс slash-маршрутов из <see cref="IntentSlashCatalog"/> (ADR 0119, 0150).</summary>
internal static class SlashRouteCatalogIndex
{
    private static readonly Lazy<Snapshot> Lazy = new(static () => Build(IntentSlashCatalog.SlashRoutes));

    public static bool TryGetRoute(string slashPath, out CatalogRouteEntry route)
    {
        if (Lazy.Value.ByPath.TryGetValue(IntentSlashCatalog.NormalizeSlashPath(slashPath), out route))
            return true;

        return CascadeIDE.Features.Forge.Infrastructure.ForgeSlashCatalogOverlay.TryGetRoute(slashPath, out route);
    }

    public static bool IsKnownIntercomInnerVerb(string group, string verb)
    {
        if (string.IsNullOrWhiteSpace(group) || string.IsNullOrWhiteSpace(verb))
            return false;

        return Lazy.Value.IntercomInnerVerbs.Contains((group.ToLowerInvariant(), verb.ToLowerInvariant()));
    }

    public static CommandArgTailKind GetArgTailKind(string slashPath)
    {
        if (CascadeIDE.Features.Forge.Infrastructure.ForgeSlashCatalogOverlay.TryGetRoute(slashPath, out var overlayRoute))
            return overlayRoute.ArgTailKindExplicit ?? CommandArgTailKind.None;

        var key = IntentSlashCatalog.NormalizeSlashPath(slashPath);
        if (SlashRouteCatalogPathsGenerated.TryGetArgTailKind(key, out var generated))
            return (CommandArgTailKind)generated;

        if (Lazy.Value.ArgTailKind.TryGetValue(key, out var kind))
            return kind;

        return CommandArgTailKind.None;
    }

    public static bool RouteRequiresArgTail(string slashPath) =>
        GetArgTailKind(slashPath) == CommandArgTailKind.Required;

    public static bool AcceptsOptionalArgTail(string slashPath) =>
        GetArgTailKind(slashPath) == CommandArgTailKind.Optional;

    public static bool TryGetIntercomHandler(string slashPath, out string? handlerId)
    {
        handlerId = null;
        if (!TryGetRoute(slashPath, out var route))
            return false;

        handlerId = route.IntercomHandlerId;
        return !string.IsNullOrWhiteSpace(handlerId);
    }

    private static Snapshot Build(IReadOnlyDictionary<string, CatalogRouteEntry> routes)
    {
        var byPath = new Dictionary<string, CatalogRouteEntry>(routes, StringComparer.OrdinalIgnoreCase);
        var intercomVerbs = new HashSet<(string Group, string Verb)>();
        var argTailKind = new Dictionary<string, CommandArgTailKind>(StringComparer.OrdinalIgnoreCase);
        var paths = routes.Keys.OrderBy(static p => p.Length).ToList();

        foreach (var path in paths)
        {
            if (!path.StartsWith("/intercom ", StringComparison.OrdinalIgnoreCase))
                continue;

            var body = path["/intercom ".Length..];
            var space = body.IndexOf(' ');
            if (space < 0)
                continue;

            var group = body[..space];
            var rest = body[(space + 1)..].Trim();
            var verbSpace = rest.IndexOf(' ');
            var verb = verbSpace < 0 ? rest : rest[..verbSpace];
            if (verb.Length > 0)
                intercomVerbs.Add((group.ToLowerInvariant(), verb.ToLowerInvariant()));
        }

        foreach (var path in paths)
            argTailKind[path] = inferArgTailKind(path, byPath, paths);

        return new Snapshot(byPath, intercomVerbs, argTailKind);
    }

    /// <summary>Fallback, если в TOML нет <c>arg_tail</c> (ADR 0150: в bundled catalog — всегда явно).</summary>
    private static CommandArgTailKind inferArgTailKind(
        string path,
        IReadOnlyDictionary<string, CatalogRouteEntry> byPath,
        IReadOnlyList<string> allPaths)
    {
        if (!byPath.TryGetValue(path, out var route))
            return CommandArgTailKind.None;

        if (route.ArgTailKindExplicit is { } explicitKind)
            return explicitKind;

        if (route.AutoRunOnCommit && !route.AutoRunRequiresArgs)
            return CommandArgTailKind.None;

        if (route.Completion != SlashCompletionKind.None)
            return CommandArgTailKind.Required;

        var prefix = path + " ";
        if (allPaths.Any(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            return CommandArgTailKind.Required;

        if (path.EndsWith(" open", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("dialog", StringComparison.OrdinalIgnoreCase))
        {
            return CommandArgTailKind.Required;
        }

        if (!string.IsNullOrWhiteSpace(route.CommandId)
            && IdeCommandsArgs.TryGetArgs(route.CommandId, out var args)
            && args.Length > 0
            && args.All(static a => !a.Required))
        {
            return CommandArgTailKind.Optional;
        }

        return CommandArgTailKind.None;
    }

    private sealed record Snapshot(
        Dictionary<string, CatalogRouteEntry> ByPath,
        HashSet<(string Group, string Verb)> IntercomInnerVerbs,
        Dictionary<string, CommandArgTailKind> ArgTailKind);
}
