// SPDX-License-Identifier: MIT

using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>A blueprint built from a placed instance, with what was left behind.</summary>
    /// <param name="Document">The new, unsaved blueprint document.</param>
    /// <param name="Dropped">Human-readable notes on each placement-only field removed or collapsed, so the host can show them.</param>
    public sealed record BlueprintFromInstanceResult(JsonGffDocument Document, IReadOnlyList<string> Dropped);
}
