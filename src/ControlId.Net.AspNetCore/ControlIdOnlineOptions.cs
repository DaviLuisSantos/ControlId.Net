using System;
using System.Collections.Generic;
using System.Threading;
using ControlId.Access.Online;

namespace ControlId.AspNetCore;

/// <summary>
/// Comportamento das rotas do modo online (<c>MapControlIdOnline</c>) quando o <see cref="IOnlineAccessHandler"/> não decide.
/// Configure com <c>services.Configure&lt;ControlIdOnlineOptions&gt;(o =&gt; ...)</c>; sem configuração valem os padrões.
/// </summary>
public sealed class ControlIdOnlineOptions
{
    /// <summary>Padrão de <see cref="DecisionTimeout"/>: 3 segundos (o equipamento espera até 5 s).</summary>
    public static readonly TimeSpan DefaultDecisionTimeout = TimeSpan.FromSeconds(3);

    private OnlineAuthorization _fallbackAuthorization = OnlineAuthorization.Deny(message: "Sistema indisponível");
    private TimeSpan _decisionTimeout = DefaultDecisionTimeout;
    private int _userImageNotFoundStatus = 404;

    /// <summary>
    /// Resposta (HTTP 200) enviada ao equipamento quando o handler lança exceção, devolve <see langword="null"/>, estoura o
    /// <see cref="DecisionTimeout"/> ou quando a requisição não pode ser interpretada. Evita o 500, que o equipamento conta como
    /// falha de comunicação e que o leva à contingência. O padrão nega o acesso com a mensagem "Sistema indisponível".
    /// </summary>
    /// <exception cref="ArgumentNullException">Valor nulo.</exception>
    public OnlineAuthorization FallbackAuthorization
    {
        get => _fallbackAuthorization;
        set => _fallbackAuthorization = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Tempo máximo que o <see cref="IOnlineAccessHandler.AuthorizeAsync"/> tem para decidir (padrão 3 s). Vencido o prazo, o
    /// <see cref="CancellationToken"/> do handler é cancelado e o equipamento recebe o <see cref="FallbackAuthorization"/>.
    /// <see cref="Timeout.InfiniteTimeSpan"/> desliga o prazo.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Valor menor ou igual a zero que não seja <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
    public TimeSpan DecisionTimeout
    {
        get => _decisionTimeout;
        set => _decisionTimeout = value > TimeSpan.Zero || value == Timeout.InfiniteTimeSpan
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "O prazo de decisão do modo online deve ser maior que zero (ou Timeout.InfiniteTimeSpan).");
    }

    /// <summary>
    /// Quando <see langword="true"/>, um corpo sem <c>Content-Type</c> que pareça um formulário
    /// (<c>application/x-www-form-urlencoded</c>: texto ASCII imprimível com pelo menos um <c>campo=valor</c>) é lido como
    /// formulário nas rotas de identificação, como alguns firmwares o enviam. Padrão <see langword="false"/>: sem
    /// <c>Content-Type</c> de formulário, o corpo é tratado como binário (biometria).
    /// </summary>
    public bool ParseFormWithoutContentType { get; set; }

    /// <summary>
    /// Rotas extras que usam o mesmo tratamento das rotas de identificação (<c>new_user_identified</c>), por exemplo
    /// <c>"api/notification/catra_event"</c>. O caminho é relativo ao prefixo de <c>MapControlIdOnline</c> e vai como
    /// escrito (nada de <c>.fcgi</c> é acrescentado); o evento é lido como <see cref="UserIdentifiedEvent"/>. A lista é lida
    /// uma vez, na chamada de <c>MapControlIdOnline</c>. Padrão: nenhuma.
    /// </summary>
    public IList<string> AdditionalIdentificationRoutes { get; } = new List<string>();

    /// <summary>
    /// Quando <see langword="true"/>, toda resposta das rotas online leva <c>Cache-Control: no-store</c> e (em HTTP/1.x)
    /// <c>Connection: close</c>. Padrão <see langword="false"/>.
    /// </summary>
    public bool NoCacheHeaders { get; set; }

    /// <summary>
    /// Código HTTP de <c>GET user_get_image</c> quando o handler não devolve foto (padrão 404; alguns sistemas preferem 204).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Valor fora de 200 a 599.</exception>
    public int UserImageNotFoundStatus
    {
        get => _userImageNotFoundStatus;
        set => _userImageNotFoundStatus = value is >= 200 and <= 599
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "O status de foto ausente deve estar entre 200 e 599.");
    }

    /// <summary>
    /// Quando não nulo, <c>GET device_is_alive</c> responde 200 com este texto (<c>text/plain</c>) em vez de um corpo vazio.
    /// O POST segue vazio. Padrão <see langword="null"/>.
    /// </summary>
    public string? DeviceIsAliveGetBody { get; set; }
}
