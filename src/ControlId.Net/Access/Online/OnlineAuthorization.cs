using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using ControlId.Internal;

namespace ControlId.Access.Online;

/// <summary>
/// Decisão do servidor sobre uma tentativa de acesso: a resposta (<c>result</c>) dos eventos do modo online
/// e o corpo de <c>remote_user_authorization.fcgi</c>.
/// </summary>
public sealed class OnlineAuthorization
{
    /// <summary>Resultado: concedido, negado, não identificado...</summary>
    [JsonPropertyName("event")]
    public AccessEventType Event { get; set; }

    /// <summary>Usuário identificado.</summary>
    [JsonPropertyName("user_id")]
    public long? UserId { get; set; }

    /// <summary>Nome exibido no display.</summary>
    [JsonPropertyName("user_name")]
    public string? UserName { get; set; }

    /// <summary>
    /// <c>true</c> se o usuário tem foto: o equipamento então pede a imagem em <c>GET user_get_image.fcgi</c> ao servidor.
    /// </summary>
    [JsonPropertyName("user_image")]
    public bool? UserImage { get; set; }

    /// <summary>SHA-1 da foto, para o equipamento reaproveitar a que já tem em cache.</summary>
    [JsonPropertyName("user_image_hash")]
    public string? UserImageHash { get; set; }

    /// <summary>Portal do acesso.</summary>
    [JsonPropertyName("portal_id")]
    public long? PortalId { get; set; }

    /// <summary>Ações que o equipamento executa (abrir porta, SecBox, catraca). Veja <see cref="DeviceAction.OpenDoor"/>.</summary>
    [JsonPropertyName("actions")]
    public List<DeviceAction>? Actions { get; set; }

    /// <summary>1 para dedo de pânico, 0 para identificação comum.</summary>
    [JsonPropertyName("duress")]
    public int? Duress { get; set; }

    /// <summary>Mensagem exibida no display.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    /// <summary>Concede o acesso executando <paramref name="actions"/> (ex.: <c>DeviceAction.OpenDoor(1)</c>).</summary>
    public static OnlineAuthorization Grant(long? userId, string? userName, params DeviceAction[] actions) => new()
    {
        Event = AccessEventType.AccessGranted,
        UserId = userId,
        UserName = userName,
        Actions = actions?.ToList() ?? new List<DeviceAction>(),
    };

    /// <summary>Nega o acesso.</summary>
    public static OnlineAuthorization Deny(long? userId = null, string? userName = null, string? message = null) => new()
    {
        Event = AccessEventType.AccessDenied,
        UserId = userId,
        UserName = userName,
        Message = message,
    };

    /// <summary>Credencial não reconhecida.</summary>
    public static OnlineAuthorization NotIdentified(string? message = null) => new()
    {
        Event = AccessEventType.NotIdentified,
        Message = message,
    };

    /// <summary>
    /// Identificador do usuário como texto, para quando o aplicativo guarda ids que nem sempre são números. Quando não é
    /// <see langword="null"/>, vale no lugar de <see cref="UserId"/> na resposta: sai como número se o texto for um inteiro,
    /// senão como string JSON (um texto vazio sai como <c>""</c>). Só afeta <see cref="ToResponseJson"/>. Padrão:
    /// <see langword="null"/> (usa <see cref="UserId"/>).
    /// </summary>
    [JsonIgnore]
    public string? UserIdText { get; set; }

    /// <summary>
    /// Identificador do portal como texto; mesma regra de <see cref="UserIdText"/> (inteiro vira número, o resto vira string,
    /// inclusive <c>""</c>). Quando não é <see langword="null"/>, vale no lugar de <see cref="PortalId"/> na resposta.
    /// Padrão: <see langword="null"/> (usa <see cref="PortalId"/>, omitido se também nulo).
    /// </summary>
    [JsonIgnore]
    public string? PortalIdText { get; set; }

    /// <summary>
    /// Corpo da resposta aos eventos de identificação: <c>{"result": {...}}</c>. As chaves saem na ordem <c>event</c>,
    /// <c>user_id</c>, <c>user_name</c>, <c>user_image</c>, <c>user_image_hash</c>, <c>portal_id</c>, <c>actions</c>,
    /// <c>duress</c>, <c>message</c>; as nulas são omitidas.
    /// </summary>
    public string ToResponseJson()
    {
        if (UserIdText is null && PortalIdText is null)
        {
            return ControlIdJson.Serialize(new Dictionary<string, object> { ["result"] = this });
        }

        var shape = new TextIdShape
        {
            Event = Event,
            UserId = UserIdText is null ? UserId : NumberOrText(UserIdText),
            UserName = UserName,
            UserImage = UserImage,
            UserImageHash = UserImageHash,
            PortalId = PortalIdText is null ? PortalId : NumberOrText(PortalIdText),
            Actions = Actions,
            Duress = Duress,
            Message = Message,
        };
        return ControlIdJson.Serialize(new Dictionary<string, object> { ["result"] = shape });
    }

    private static object NumberOrText(string text) =>
        long.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number
            : text;

    // Mesma forma e ordem de OnlineAuthorization, com os ids como número ou texto (só usada com UserIdText/PortalIdText).
    private sealed class TextIdShape
    {
        [JsonPropertyName("event")]
        public AccessEventType Event { get; set; }

        [JsonPropertyName("user_id")]
        public object? UserId { get; set; }

        [JsonPropertyName("user_name")]
        public string? UserName { get; set; }

        [JsonPropertyName("user_image")]
        public bool? UserImage { get; set; }

        [JsonPropertyName("user_image_hash")]
        public string? UserImageHash { get; set; }

        [JsonPropertyName("portal_id")]
        public object? PortalId { get; set; }

        [JsonPropertyName("actions")]
        public List<DeviceAction>? Actions { get; set; }

        [JsonPropertyName("duress")]
        public int? Duress { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
