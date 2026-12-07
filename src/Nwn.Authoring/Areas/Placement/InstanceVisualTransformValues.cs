namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>
    /// The nine visual-transform components of one instance, with missing components already
    /// resolved to their defaults (scale 1, rotation 0, translation 0).
    /// </summary>
    public readonly record struct InstanceVisualTransformValues(
        double ScaleX, double ScaleY, double ScaleZ,
        double RotateX, double RotateY, double RotateZ,
        double TranslateX, double TranslateY, double TranslateZ)
    {
        /// <summary>The identity transform.</summary>
        public static InstanceVisualTransformValues Default { get; } =
            new(1, 1, 1, 0, 0, 0, 0, 0, 0);

        /// <summary>Reads one component.</summary>
        public double Get(InstanceVisualTransformComponent component) => component switch
        {
            InstanceVisualTransformComponent.ScaleX => ScaleX,
            InstanceVisualTransformComponent.ScaleY => ScaleY,
            InstanceVisualTransformComponent.ScaleZ => ScaleZ,
            InstanceVisualTransformComponent.RotateX => RotateX,
            InstanceVisualTransformComponent.RotateY => RotateY,
            InstanceVisualTransformComponent.RotateZ => RotateZ,
            InstanceVisualTransformComponent.TranslateX => TranslateX,
            InstanceVisualTransformComponent.TranslateY => TranslateY,
            InstanceVisualTransformComponent.TranslateZ => TranslateZ,
            _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
        };
    }
}
