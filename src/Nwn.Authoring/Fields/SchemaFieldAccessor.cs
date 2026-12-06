using System.Globalization;
using System.Text;

using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Fields
{
    /// <summary>
    /// Interprets a FieldDescriptor against a JsonGffDocument root: typed reads with sensible
    /// defaults for absent fields, and writes that create the field (with the descriptor's
    /// GFF type, at nwn_gff's sorted position) when it does not exist yet. All writes flow
    /// through the ambient edit scope, so they participate in transactions and undo.
    /// </summary>
    public static class SchemaFieldAccessor
    {
        /// <param name="document">The document whose root holds the field.</param>
        /// <param name="descriptor">The field to read.</param>
        /// <param name="resolveStrRef">
        /// Resolves a TLK strref, or null when no TLK is loaded. A localized field can carry a strref
        /// with no language-0 override - <c>zep_throwrug056.utp.json</c> stores its <c>LocName</c> that
        /// way - and reading only the override showed those blueprints with a blank Name, which looks
        /// like missing data rather than text that lives in the TLK.
        /// </param>
        public static string GetText(
            JsonGffDocument document, FieldDescriptor descriptor, Func<uint, string?>? resolveStrRef = null)
        {
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            if (field == null)
                return string.Empty;

            if (descriptor.Kind != EditorKind.LocString)
                return field.GetString();

            var locString = new LocString(field);
            var text = locString.Text;
            if (text != null)
                return text;

            // Only when there is no override to show. An empty override that a builder typed
            // deliberately still wins over the strref, because that is the value in this file.
            if (resolveStrRef != null && locString.StrRef is { } strRef)
                return resolveStrRef(strRef) ?? string.Empty;

            return text ?? string.Empty;
        }

        public static long GetInteger(JsonGffDocument document, FieldDescriptor descriptor)
        {
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            return field?.GetInteger() ?? 0;
        }

        public static double GetFloat(JsonGffDocument document, FieldDescriptor descriptor)
        {
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            return field?.GetDouble() ?? 0.0;
        }

        public static bool GetBool(JsonGffDocument document, FieldDescriptor descriptor)
        {
            return GetInteger(document, descriptor) != 0;
        }

        public static void SetText(JsonGffDocument document, FieldDescriptor descriptor, string value)
        {
            if (descriptor.Kind == EditorKind.LocString)
            {
                var locField = GetOrCreate(document, descriptor);
                new LocString(locField).Text = value;
                return;
            }

            JsonGffField.ValidateStringValue(descriptor.FieldType, value);
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            if (field == null)
            {
                OwnerForWrite(document, descriptor).Add(descriptor.FieldName,
                    JsonGffField.CreateScalar(descriptor.FieldType, JsonStringCodec.Encode(value)));
                return;
            }

            field.SetString(value);
        }

        public static void SetInteger(JsonGffDocument document, FieldDescriptor descriptor, long value)
        {
            value = Clamp(descriptor, value);
            JsonGffField.ValidateIntegerValue(descriptor.FieldType, value);
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            if (field == null)
            {
                var raw = Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture));
                OwnerForWrite(document, descriptor).Add(descriptor.FieldName, JsonGffField.CreateScalar(descriptor.FieldType, raw));
                return;
            }

            field.SetInteger(value);
        }

        public static void SetFloat(JsonGffDocument document, FieldDescriptor descriptor, double value)
        {
            // Validate the value as it will be stored: narrowing a large finite double to a
            // 32-bit float can itself overflow to infinity.
            JsonGffField.ValidateFiniteValue(
                descriptor.FieldType == GffFieldType.Float ? (float)value : value);
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            if (field == null)
            {
                var text = descriptor.FieldType == GffFieldType.Float
                    ? NimFloatFormatter.Format((float)value)
                    : NimFloatFormatter.Format(value);
                OwnerForWrite(document, descriptor).Add(descriptor.FieldName,
                    JsonGffField.CreateScalar(descriptor.FieldType, Encoding.ASCII.GetBytes(text)));
                return;
            }

            if (descriptor.FieldType == GffFieldType.Float)
                field.SetSingle((float)value);
            else
                field.SetDouble(value);
        }

        public static void SetBool(JsonGffDocument document, FieldDescriptor descriptor, bool value)
        {
            SetInteger(document, descriptor, value ? 1 : 0);
        }

        /// <summary>True when the bit of <see cref="FieldDescriptor.BitMask"/> is set in the stored value.</summary>
        public static bool GetBit(JsonGffDocument document, FieldDescriptor descriptor)
        {
            return (GetInteger(document, descriptor) & descriptor.BitMask) != 0;
        }

        /// <summary>
        /// Sets or clears only the descriptor's bit, leaving every other bit as stored. A write that
        /// would not change the stored value does nothing, so an untouched file stays untouched.
        /// </summary>
        public static void SetBit(JsonGffDocument document, FieldDescriptor descriptor, bool value)
        {
            if (descriptor.BitMask == 0)
                throw new InvalidOperationException($"Field '{descriptor.FieldName}' declares no bit mask.");

            var current = GetInteger(document, descriptor);
            var updated = value ? current | descriptor.BitMask : current & ~descriptor.BitMask;
            if (updated != current)
                SetInteger(document, descriptor, updated);
        }

        /// <summary>Limits a slider value to the descriptor's range; other kinds pass through.</summary>
        public static long Clamp(FieldDescriptor descriptor, long value)
        {
            if (descriptor.Kind != EditorKind.Slider)
                return value;

            if (descriptor.Minimum is { } minimum && value < minimum)
                value = minimum;
            if (descriptor.Maximum is { } maximum && value > maximum)
                value = maximum;
            return value;
        }

        /// <summary>The struct holding the field, or null when its parent struct is absent.</summary>
        private static JsonGffStruct? Owner(JsonGffDocument document, FieldDescriptor descriptor)
        {
            if (descriptor.ParentStruct == null)
                return document.Root;

            return document.Root.GetOrNull(descriptor.ParentStruct)?.Struct;
        }

        /// <summary>The struct to write the field into, creating the parent struct when it is missing.</summary>
        private static JsonGffStruct OwnerForWrite(JsonGffDocument document, FieldDescriptor descriptor)
        {
            if (descriptor.ParentStruct == null)
                return document.Root;

            var parent = document.Root.GetOrNull(descriptor.ParentStruct);
            if (parent == null)
            {
                parent = JsonGffField.CreateStruct(descriptor.ParentStructId);
                document.Root.Add(descriptor.ParentStruct, parent);
            }

            return parent.Struct ?? throw new InvalidOperationException(
                $"Field '{descriptor.ParentStruct}' is not a struct.");
        }

        private static JsonGffField GetOrCreate(JsonGffDocument document, FieldDescriptor descriptor)
        {
            var field = Owner(document, descriptor)?.GetOrNull(descriptor.FieldName);
            if (field != null)
                return field;

            field = descriptor.FieldType == GffFieldType.CExoLocString
                ? JsonGffField.CreateLocString()
                : JsonGffField.CreateScalar(descriptor.FieldType, JsonStringCodec.Encode(string.Empty));
            OwnerForWrite(document, descriptor).Add(descriptor.FieldName, field);
            return field;
        }
    }
}
