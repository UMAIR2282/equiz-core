using System.Text.Json;
using System.Text.Json.Serialization;
using Extensions;
using EQuiz.Objects;

namespace EQuiz.Objects.Serializers
{
    public class InterfaceTagConverter : JsonConverter<InterfaceTags>
    {
        public static InterfaceTags ParseTag(string value)
        {
            foreach (InterfaceTags i in Enum.GetValues(typeof(InterfaceTags)))
            {
                if (value.Equals(i.ToDescription()))
                {
                    return i;
                }
            }
            return default(InterfaceTags);
        }

        public override InterfaceTags Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options) =>
                InterfaceTagConverter.ParseTag(reader.GetString());

        public override void Write(
            Utf8JsonWriter writer,
            InterfaceTags interfaceTag,
            JsonSerializerOptions options) =>
                writer.WriteStringValue(interfaceTag.ToDescription());
    }
}