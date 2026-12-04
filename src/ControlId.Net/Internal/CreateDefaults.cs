using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ControlId.Internal;

/// <summary>Valores que o equipamento exige ao criar objetos e que a biblioteca completa quando o chamador não os informa.</summary>
internal static class CreateDefaults
{
    /// <summary>
    /// O equipamento recusa criar usuário sem <c>registration</c> ("NOT NULL constraint failed: users.registration", iDFace
    /// 6.9.12). Na criação, a matrícula ausente vira <c>""</c>; num modify isso apagaria a que já existe, então só vale aqui.
    /// Os outros objetos seguem como vieram.
    /// </summary>
    public static object ForCreate<T>(string @object, List<T> values)
    {
        if (!string.Equals(@object, "users", StringComparison.Ordinal))
        {
            return values;
        }

        var result = new List<JsonNode?>(values.Count);
        foreach (var value in values)
        {
            var node = value is null ? null : JsonSerializer.SerializeToNode(value, value.GetType(), ControlIdJson.Options);
            if (node is JsonObject row && row["registration"] is null)
            {
                row["registration"] = string.Empty;
            }

            result.Add(node);
        }

        return result;
    }
}
