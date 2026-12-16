using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Common.Time
{
    /// <summary>
    /// Ensures DateTime values read from JSON or serialized from EF Core (often DateTimeKind.Unspecified)
    /// are consistently treated as UTC with a trailing 'Z' for browser local-time conversion.
    /// </summary>
    public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => reader.GetDateTime().NormalizeToUtc();

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.NormalizeToUtc());
    }
}
