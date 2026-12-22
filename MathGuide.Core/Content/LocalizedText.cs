using System.Text.Json;
using System.Text.Json.Serialization;
using MathGuide.Localization;

namespace MathGuide.Content;

/// <summary>
/// Text in one or more languages. In JSON it is either a plain string (Azerbaijani, or a
/// language-neutral formula) or an object such as <c>{ "az": "...", "ru": "..." }</c>.
/// </summary>
[JsonConverter(typeof(LocalizedTextConverter))]
public sealed record LocalizedText(string Az, string? Ru = null)
{
    public static readonly LocalizedText Empty = new(string.Empty);

    public string Current => Get(L.Language);

    public string Get(string language) =>
        language == L.Russian && !string.IsNullOrWhiteSpace(Ru) ? Ru : Az;

    public override string ToString() => Current;
}

public sealed class LocalizedTextConverter : JsonConverter<LocalizedText>
{
    public override LocalizedText Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return new LocalizedText(reader.GetString()!);
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Localized text must be a string or an object.");

        string? az = null, ru = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            switch (name)
            {
                case "az": az = reader.GetString(); break;
                case "ru": ru = reader.GetString(); break;
                default: throw new JsonException($"Unknown language '{name}' in localized text.");
            }
        }

        return new LocalizedText(az ?? throw new JsonException("Localized text needs an 'az' value."), ru);
    }

    public override void Write(Utf8JsonWriter writer, LocalizedText value, JsonSerializerOptions options)
    {
        if (value.Ru is null)
        {
            writer.WriteStringValue(value.Az);
            return;
        }

        writer.WriteStartObject();
        writer.WriteString("az", value.Az);
        writer.WriteString("ru", value.Ru);
        writer.WriteEndObject();
    }
}
