namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// Which part of the existing area stays fixed when it is resized. North is the high-row (+Y)
/// side and east the high-column (+X) side. A grow or shrink happens on the opposite side(s); on
/// a centred axis an odd change leaves the extra tile on the east / north side.
/// </summary>
public enum AreaResizeAnchor
{
    SouthWest,
    South,
    SouthEast,
    West,
    Center,
    East,
    NorthWest,
    North,
    NorthEast
}
