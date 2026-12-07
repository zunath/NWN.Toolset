// SPDX-License-Identifier: MIT

namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>Choices for <see cref="InstanceBlueprintBuilder.Create"/>; null members keep the defaults.</summary>
    /// <param name="Tag">The tag the new blueprint carries. Null keeps the instance's tag, falling back to the new resref when the instance has none.</param>
    /// <param name="PaletteId">The toolset palette node to file the blueprint under. Null writes no palette field, because the instance does not know a palette and a guess would file it somewhere wrong.</param>
    /// <param name="Comment">The blueprint comment, written only when given.</param>
    public sealed record BlueprintFromInstanceOptions(string? Tag = null, byte? PaletteId = null, string? Comment = null);
}
