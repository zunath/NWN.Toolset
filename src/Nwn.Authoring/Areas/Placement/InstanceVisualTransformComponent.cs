namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>
    /// One component of an instance's enhanced-edition visual transform. The numeric values are the
    /// indexes the transform helpers use and must stay stable.
    /// </summary>
    public enum InstanceVisualTransformComponent
    {
        /// <summary>Scale along X; the default is 1.</summary>
        ScaleX = 0,
        /// <summary>Scale along Y; the default is 1.</summary>
        ScaleY = 1,
        /// <summary>Scale along Z; the default is 1.</summary>
        ScaleZ = 2,
        /// <summary>Rotation about X in degrees; the default is 0.</summary>
        RotateX = 3,
        /// <summary>Rotation about Y in degrees; the default is 0.</summary>
        RotateY = 4,
        /// <summary>Rotation about Z in degrees; the default is 0.</summary>
        RotateZ = 5,
        /// <summary>Offset along X in metres; the default is 0.</summary>
        TranslateX = 6,
        /// <summary>Offset along Y in metres; the default is 0.</summary>
        TranslateY = 7,
        /// <summary>Offset along Z in metres; the default is 0.</summary>
        TranslateZ = 8,
    }
}
