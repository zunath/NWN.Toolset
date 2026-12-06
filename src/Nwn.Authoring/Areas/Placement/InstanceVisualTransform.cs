using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;

using ResourceType = Nwn.Authoring.Resources.ModuleResourceType;

namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>
    /// Reads and writes an instance's enhanced-edition visual transform (scale, rotation in
    /// degrees, translation) without disturbing anything it does not change.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The corpus stores the transform two ways and never both on one instance. <c>VisualTransform</c>
    /// is a struct of plain floats holding only the components that differ from the default;
    /// <c>VisTransformList</c> is the animatable form, a one-element list whose component structs
    /// carry the value under <c>ValueTo</c>. Writes follow whichever form the instance already uses
    /// (the list form is what most placed objects carry), so an edit never leaves two competing
    /// representations behind.
    /// </para>
    /// <para>
    /// For the plain form, a component is written only when it changes, the struct is created only
    /// when a non-default value is first written, and writing a default removes the component (and
    /// the emptied struct), so an instance the user never touches stays byte-identical and an
    /// instance reset to defaults loses its struct. The animatable form always keeps its
    /// component structs, because the engine and the original toolset write them all.
    /// </para>
    /// Every method that writes must run inside the host's document transaction.
    /// </remarks>
    public static class InstanceVisualTransform
    {
        private const string StructFieldName = "VisualTransform";
        private const string ListFieldName = "VisTransformList";
        private const string AnimatedValueField = "ValueTo";
        private const uint StructId = 6;

        private static readonly InstanceVisualTransformComponent[] AllComponents =
            Enum.GetValues<InstanceVisualTransformComponent>();

        /// <summary>
        /// Whether instances of <paramref name="type"/> are offered a visual transform. The corpus
        /// carries it on placeables and doors (both forms); creatures only in the animatable form.
        /// </summary>
        public static bool Supports(ResourceType type) => type is ResourceType.Utp or ResourceType.Utd;

        /// <summary>Reads the instance's transform, with missing components at their defaults.</summary>
        public static InstanceVisualTransformValues Read(JsonGffStruct instance)
        {
            ArgumentNullException.ThrowIfNull(instance);
            var reader = InstanceFieldMap.ComponentReader(instance);
            if (reader == null)
                return InstanceVisualTransformValues.Default;

            double Value(InstanceVisualTransformComponent component) =>
                reader(component.ToString()) ?? DefaultOf(component);

            return new InstanceVisualTransformValues(
                Value(InstanceVisualTransformComponent.ScaleX),
                Value(InstanceVisualTransformComponent.ScaleY),
                Value(InstanceVisualTransformComponent.ScaleZ),
                Value(InstanceVisualTransformComponent.RotateX),
                Value(InstanceVisualTransformComponent.RotateY),
                Value(InstanceVisualTransformComponent.RotateZ),
                Value(InstanceVisualTransformComponent.TranslateX),
                Value(InstanceVisualTransformComponent.TranslateY),
                Value(InstanceVisualTransformComponent.TranslateZ));
        }

        /// <summary>Whether every component of the instance's transform is at its default.</summary>
        public static bool IsDefault(JsonGffStruct instance) =>
            AllComponents.All(component =>
                (float)Read(instance).Get(component) == (float)DefaultOf(component));

        /// <summary>Sets the same scale on all three axes, writing only the axes that change.</summary>
        public static void SetUniformScale(JsonGffStruct instance, double scale)
        {
            SetComponent(instance, InstanceVisualTransformComponent.ScaleX, scale);
            SetComponent(instance, InstanceVisualTransformComponent.ScaleY, scale);
            SetComponent(instance, InstanceVisualTransformComponent.ScaleZ, scale);
        }

        /// <summary>Writes every component of <paramref name="values"/> that differs from the instance's.</summary>
        public static void Set(JsonGffStruct instance, InstanceVisualTransformValues values)
        {
            foreach (var component in AllComponents)
                SetComponent(instance, component, values.Get(component));
        }

        /// <summary>
        /// Sets one component. A value equal to what the instance already reads is not written; a
        /// default value on the plain form removes the component instead of storing it.
        /// </summary>
        public static void SetComponent(JsonGffStruct instance, InstanceVisualTransformComponent component, double value)
        {
            ArgumentNullException.ThrowIfNull(instance);
            var target = (float)value;
            JsonGffField.ValidateFiniteValue(target);
            var name = component.ToString();
            var defaultValue = (float)DefaultOf(component);

            if (AnimatedEntry(instance) is { } entry)
            {
                SetAnimatedComponent(entry, name, target, defaultValue);
                return;
            }

            var transform = instance.GetOrNull(StructFieldName)?.Struct;
            var current = transform?.GetSingleOrNull(name);
            if (target == defaultValue)
            {
                if (transform == null || current == null)
                    return;

                transform.Remove(name);
                if (transform.Entries.Count == 0)
                    instance.Remove(StructFieldName);
                return;
            }

            if (current == target)
                return;

            if (transform != null)
            {
                transform.SetSingle(name, target);
                return;
            }

            var created = JsonGffField.CreateStruct(StructId);
            created.Struct!.SetSingle(name, target);
            instance.Add(StructFieldName, created);
        }

        /// <summary>
        /// Returns the instance to the identity transform: the plain struct is removed entirely; the
        /// animatable form keeps its structure with every component back at its default.
        /// </summary>
        public static void Reset(JsonGffStruct instance)
        {
            ArgumentNullException.ThrowIfNull(instance);
            if (AnimatedEntry(instance) is { } entry)
            {
                foreach (var component in AllComponents)
                    SetAnimatedComponent(entry, component.ToString(), (float)DefaultOf(component), (float)DefaultOf(component), createIfMissing: false);
                return;
            }

            instance.Remove(StructFieldName);
        }

        private static void SetAnimatedComponent(
            JsonGffStruct entry, string name, float target, float defaultValue, bool createIfMissing = true)
        {
            if (entry.GetOrNull(name)?.Struct is { } component)
            {
                if (component.GetSingleOrNull(AnimatedValueField) != target)
                    component.SetSingle(AnimatedValueField, target);
                return;
            }

            if (!createIfMissing || target == defaultValue)
                return;

            var created = JsonGffField.CreateStruct(0);
            var body = created.Struct!;
            body.SetInt("LerpType", GffFieldType.Int, 0);
            body.SetInt("TimerType", GffFieldType.Int, 0);
            body.SetSingle(AnimatedValueField, target);
            entry.Add(name, created);
        }

        /// <summary>The animatable form's single entry, when the instance uses that form.</summary>
        private static JsonGffStruct? AnimatedEntry(JsonGffStruct instance) =>
            instance.GetOrNull(StructFieldName)?.Struct != null
                ? null
                : instance.GetOrNull(ListFieldName)?.Elements?.FirstOrDefault();

        private static double DefaultOf(InstanceVisualTransformComponent component) =>
            InstanceVisualTransformValues.Default.Get(component);
    }
}
