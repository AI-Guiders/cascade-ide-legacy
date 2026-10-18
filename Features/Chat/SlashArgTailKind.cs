#nullable enable

namespace CascadeIDE.Features.Chat;

/// <summary>Re-export platform CommandArgTailKind (GUIDERS-ADR-0003 P5).</summary>
public enum CommandArgTailKind
{
    None = AIGuiders.Platform.CommandPlane.CommandArgTailKind.None,
    Optional = AIGuiders.Platform.CommandPlane.CommandArgTailKind.Optional,
    Required = AIGuiders.Platform.CommandPlane.CommandArgTailKind.Required,
}

