#nullable enable

using AIGuiders.Platform.CommandPlane;
using CascadeIDE.Features.Chat;
using CascadeIDE.Services;

namespace CascadeIDE.Features.Forge.Infrastructure;

/// <summary>Runtime overlay of forge <c>capabilities.commands[]</c> into CIDE slash catalog (Phase D).</summary>
public static class ForgeSlashCatalogOverlay
{
    private static readonly object Gate = new();
    private static string? _baseUrl;
    private static CommandCatalogIndex _catalog = CommandCatalogIndex.Empty;
    private static Dictionary<string, CascadeIDE.Services.CatalogRouteEntry> _routes = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, ChatCommandDescriptor> _descriptors = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsActive
    {
        get
        {
            lock (Gate)
                return _routes.Count > 0;
        }
    }

    public static async Task<(bool Ok, string Message)> RefreshAsync(
        string baseUrl,
        string? apiToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var commands = await ForgeCapabilitiesClient.FetchCommandsAsync(baseUrl, apiToken, cancellationToken)
                .ConfigureAwait(false);
            Apply(baseUrl.Trim().TrimEnd('/'), commands);
            return (true, $"Forge slash catalog: {commands.Count} command(s).");
        }
        catch (Exception ex)
        {
            Clear(baseUrl);
            return (false, ex.Message);
        }
    }

    public static void Clear(string? baseUrl = null)
    {
        lock (Gate)
        {
            if (baseUrl is not null
                && _baseUrl is not null
                && !string.Equals(_baseUrl, baseUrl.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _baseUrl = null;
            _catalog = CommandCatalogIndex.Empty;
            _routes = new Dictionary<string, CascadeIDE.Services.CatalogRouteEntry>(StringComparer.OrdinalIgnoreCase);
            _descriptors = new Dictionary<string, ChatCommandDescriptor>(StringComparer.OrdinalIgnoreCase);
        }
    }

    internal static void ApplyForTests(IReadOnlyList<CommandDescriptor> commands) =>
        Apply("http://forge.test", commands);

    internal static void Apply(string baseUrl, IReadOnlyList<CommandDescriptor> commands)
    {
        var overlayDescriptors = new List<CommandDescriptor>();
        var routes = new Dictionary<string, CascadeIDE.Services.CatalogRouteEntry>(StringComparer.OrdinalIgnoreCase);
        var descriptors = new Dictionary<string, ChatCommandDescriptor>(StringComparer.OrdinalIgnoreCase);

        foreach (var command in commands)
        {
            foreach (var slashPath in SelectCidePaths(command))
            {
                if (routes.ContainsKey(slashPath))
                    continue;

                var overlayDescriptor = ForCidePath(command, slashPath);
                overlayDescriptors.Add(overlayDescriptor);

                var route = ToCideRoute(overlayDescriptor, slashPath);
                routes[slashPath] = route;
                descriptors[slashPath] = ToChatDescriptor(route);
            }
        }

        var catalog = CommandCatalogIndex.FromDescriptors(overlayDescriptors);

        lock (Gate)
        {
            _baseUrl = baseUrl;
            _catalog = catalog;
            _routes = routes;
            _descriptors = descriptors;
        }
    }

    public static bool TryResolveLongestPrefix(
        IReadOnlyList<string> tokens,
        bool endsWithSpace,
        out string canonicalPath,
        out string argTail,
        out bool isExactPath,
        out bool endsWithSpaceAfterPath)
    {
        canonicalPath = "";
        argTail = "";
        isExactPath = false;
        endsWithSpaceAfterPath = false;
        if (tokens.Count == 0)
            return false;

        CommandCatalogIndex catalog;
        lock (Gate)
            catalog = _catalog;

        if (!catalog.TryResolveLongestPrefix(
                tokens,
                endsWithSpace,
                out var pathBody,
                out argTail,
                out _,
                out _,
                out _))
        {
            return false;
        }

        canonicalPath = IntentSlashCatalog.NormalizeSlashPath(pathBody);
        var pathTokenCount = pathBody.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var hasArgTail = argTail.Length > 0;
        isExactPath = pathTokenCount == tokens.Count && !endsWithSpace && !hasArgTail;
        endsWithSpaceAfterPath = endsWithSpace && !hasArgTail && pathTokenCount == tokens.Count;
        return true;
    }

    public static bool TryGetRoute(string slashPath, out CascadeIDE.Services.CatalogRouteEntry route)
    {
        lock (Gate)
            return _routes.TryGetValue(IntentSlashCatalog.NormalizeSlashPath(slashPath), out route);
    }

    public static bool TryGetDescriptor(string slashPath, out ChatCommandDescriptor descriptor)
    {
        lock (Gate)
            return _descriptors.TryGetValue(IntentSlashCatalog.NormalizeSlashPath(slashPath), out descriptor);
    }

    public static CascadeIDE.Features.Chat.CommandArgTailKind GetArgTailKind(string slashPath)
    {
        if (!TryGetRoute(slashPath, out var route))
            return CascadeIDE.Features.Chat.CommandArgTailKind.None;

        return route.ArgTailKindExplicit ?? CascadeIDE.Features.Chat.CommandArgTailKind.None;
    }

    internal static IEnumerable<CascadeIDE.Services.CatalogRouteEntry> AllRoutes
    {
        get
        {
            lock (Gate)
                return _routes.Values.ToList();
        }
    }

    internal static IEnumerable<string> SelectCidePaths(CommandDescriptor command)
    {
        var paths = new List<string>();
        foreach (var alias in command.PathAliases)
        {
            var normalized = IntentSlashCatalog.NormalizeSlashPath(alias);
            if (normalized.StartsWith("/forge ", StringComparison.OrdinalIgnoreCase))
                paths.Add(normalized);
        }

        if (paths.Count > 0)
            return paths;

        var obj = command.Object.Replace("_", " ", StringComparison.Ordinal);
        return [IntentSlashCatalog.NormalizeSlashPath($"/forge {obj} {command.Intent}")];
    }

    internal static CommandDescriptor ForCidePath(CommandDescriptor source, string cideSlashPath)
    {
        var body = cideSlashPath.Trim();
        if (body.StartsWith('/'))
            body = body[1..];

        return new CommandDescriptor
        {
            Domain = source.Domain,
            Object = source.Object,
            Intent = source.Intent,
            CommandId = source.CommandId,
            Path = body,
            Help = source.Help,
            Group = source.Group,
            ArgTail = source.ArgTail,
            ArgHint = source.ArgHint,
            ArgPickerChoices = source.ArgPickerChoices,
            Surfaces = source.Surfaces,
            RequiredCapabilities = source.RequiredCapabilities,
            Tier = source.Tier,
            PluginId = source.PluginId,
            RequiresDestructiveConfirm = source.RequiresDestructiveConfirm,
        };
    }

    private static CascadeIDE.Services.CatalogRouteEntry ToCideRoute(CommandDescriptor command, string slashPath) =>
        new(
            slashPath,
            command.CommandId,
            command.Help?.Trim() ?? command.CommandId,
            ChatSlashCommandExecutionKind.ForgeCommand,
            Group: string.IsNullOrWhiteSpace(command.Group) ? "Forge" : command.Group.Trim(),
            ArgTailKindExplicit: ToCideArgTail(command.ArgTailKind),
            Domain: command.Domain,
            Object: command.Object,
            Intent: command.Intent);

    private static ChatCommandDescriptor ToChatDescriptor(CascadeIDE.Services.CatalogRouteEntry route) =>
        new(
            route.Path,
            route.CommandId,
            route.Help,
            route.ExecutionKind,
            SlashGroup: route.Group);

    private static CascadeIDE.Features.Chat.CommandArgTailKind ToCideArgTail(AIGuiders.Platform.CommandPlane.CommandArgTailKind kind) =>
        kind switch
        {
            AIGuiders.Platform.CommandPlane.CommandArgTailKind.None => CascadeIDE.Features.Chat.CommandArgTailKind.None,
            AIGuiders.Platform.CommandPlane.CommandArgTailKind.Required => CascadeIDE.Features.Chat.CommandArgTailKind.Required,
            _ => CascadeIDE.Features.Chat.CommandArgTailKind.Optional,
        };
}
