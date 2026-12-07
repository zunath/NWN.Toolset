namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>What the builder did to a trigger's polygon in the viewport.</summary>
public enum TriggerGeometryEditKind
{
    /// <summary>A vertex was dragged somewhere else.</summary>
    VertexMoved,

    /// <summary>A vertex was added on an edge.</summary>
    VertexInserted,

    /// <summary>A vertex was deleted (a trigger never drops below three).</summary>
    VertexRemoved,
}
