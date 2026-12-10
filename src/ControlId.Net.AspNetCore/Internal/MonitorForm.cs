using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ControlId.AspNetCore.Internal;

/// <summary>Converte o corpo <c>application/x-www-form-urlencoded</c> do Monitor em um objeto JSON plano.</summary>
internal static class MonitorForm
{
    public static bool IsForm(string? contentType) =>
        contentType is not null && contentType.TrimStart().StartsWith("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);

    public static string ToJson(string form)
    {
        var pairs = QueryHelpers.ParseQuery(form.TrimStart('?'));
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var pair in pairs)
            {
                var value = pair.Value.Count > 0 ? pair.Value[pair.Value.Count - 1] ?? string.Empty : string.Empty;
                if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
                {
                    writer.WriteBoolean(pair.Key, true);
                }
                else if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
                {
                    writer.WriteBoolean(pair.Key, false);
                }
                else
                {
                    writer.WriteString(pair.Key, value);
                }
            }

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
