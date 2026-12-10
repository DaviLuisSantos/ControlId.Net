using System;

namespace ControlId.AspNetCore;

/// <summary>
/// Requisição de callback como o equipamento a enviou, entregue ao <see cref="IControlIdRawCallbackSink"/>. O corpo é
/// exatamente o que chegou: sem máscara, sem redação e sem interpretação.
/// </summary>
public sealed class ControlIdRawRequest
{
    /// <summary>Cria a cópia da requisição.</summary>
    /// <param name="path">Caminho da requisição, sem a consulta.</param>
    /// <param name="query">Consulta da requisição, com o <c>?</c> inicial, ou vazia.</param>
    /// <param name="contentType">Valor do cabeçalho <c>Content-Type</c>, quando enviado.</param>
    /// <param name="body">Bytes do corpo.</param>
    /// <param name="remoteIp">Endereço IP de quem chamou, quando conhecido.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/>, <paramref name="query"/> ou <paramref name="body"/> é <see langword="null"/>.</exception>
    public ControlIdRawRequest(string path, string query, string? contentType, byte[] body, string? remoteIp)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        Query = query ?? throw new ArgumentNullException(nameof(query));
        ContentType = contentType;
        Body = body ?? throw new ArgumentNullException(nameof(body));
        RemoteIp = remoteIp;
    }

    /// <summary>Caminho da requisição, sem a consulta (por exemplo <c>/api/notifications/door</c>).</summary>
    public string Path { get; }

    /// <summary>Consulta da requisição, com o <c>?</c> inicial (por exemplo <c>?deviceId=1</c>), ou vazia.</summary>
    public string Query { get; }

    /// <summary>Valor do cabeçalho <c>Content-Type</c>, ou <see langword="null"/> quando não foi enviado.</summary>
    public string? ContentType { get; }

    /// <summary>
    /// Bytes exatos do corpo recebido. Quando o corpo passa de <see cref="ControlIdCallbackOptions.MaxRequestBodySize"/>,
    /// vem só até esse limite mais um byte (a requisição segue para a resposta 413 sem que o resto seja lido); compare
    /// com o <c>Content-Length</c> se precisar saber o tamanho total.
    /// </summary>
    public byte[] Body { get; }

    /// <summary>Endereço IP de quem chamou, ou <see langword="null"/> quando o servidor não o informa.</summary>
    public string? RemoteIp { get; }
}
