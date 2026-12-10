using System;

namespace ControlId.AspNetCore;

/// <summary>
/// Comportamento das rotas do Monitor (<c>MapControlIdMonitor</c>). Configure com
/// <c>services.Configure&lt;ControlIdMonitorOptions&gt;(o =&gt; ...)</c>; sem configuração valem os padrões.
/// </summary>
public sealed class ControlIdMonitorOptions
{
    /// <summary>
    /// Aceita também notificações enviadas como <c>application/x-www-form-urlencoded</c>, convertendo os pares
    /// <c>chave=valor</c> para o mesmo modelo do JSON (números continuam legíveis como texto; <c>true</c>/<c>false</c>
    /// viram booleanos). Padrão: <see langword="false"/> (só JSON; um formulário vira 400).
    /// </summary>
    public bool AcceptForm { get; set; }

    /// <summary>
    /// Quando <see langword="true"/> e um <see cref="IMonitorNotificationHandler"/> lança exceção, a rota
    /// responde 200 com corpo vazio em vez de 500 (o equipamento não entra em contingência por falha do aplicativo) e chama
    /// <see cref="IControlIdRawCallbackSink.OnFailedAsync"/>, se houver sink registrado. Os demais handlers continuam rodando.
    /// Padrão: <see langword="false"/> (500).
    /// </summary>
    public bool AlwaysOk { get; set; }

    /// <summary>
    /// Quando <see langword="true"/> e <see cref="AcceptForm"/> também, um corpo sem <c>Content-Type</c> que pareça um formulário
    /// (<c>application/x-www-form-urlencoded</c>: texto ASCII imprimível com pelo menos um <c>campo=valor</c>) é lido como
    /// formulário, como o firmware antigo o envia. Sem <see cref="AcceptForm"/> esta opção não tem efeito; um corpo que
    /// declara outro <c>Content-Type</c> nunca é tratado como formulário. Padrão: <see langword="false"/>.
    /// </summary>
    public bool ParseFormWithoutContentType { get; set; }

    private int? _invalidPayloadStatus;

    /// <summary>
    /// Código HTTP enviado quando o corpo da notificação não pode ser interpretado (JSON inválido, formulário sem
    /// <see cref="AcceptForm"/> etc.). Quando definido, a rota também chama <see cref="IControlIdRawCallbackSink.OnFailedAsync"/>
    /// (se houver sink registrado) com a <see cref="ControlIdException"/> que descreve o corpo recusado, para o aplicativo
    /// gravar o corpo bruto. <see langword="null"/> (padrão) mantém o 400 e não avisa o sink. Serve a quem prefere 200, para
    /// o equipamento não reenviar um corpo que nunca será aceito. A autenticação continua valendo antes: sem token válido
    /// a resposta segue 401.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Valor fora de 200 a 599.</exception>
    public int? InvalidPayloadStatus
    {
        get => _invalidPayloadStatus;
        set => _invalidPayloadStatus = value is null or (>= 200 and <= 599)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "O status de corpo inválido deve estar entre 200 e 599.");
    }

    /// <summary>
    /// Quando <see langword="true"/> (padrão), um caminho terminado em <c>notifications</c> também é mapeado no singular
    /// (<c>api/notification/{endpoint}</c>), pois o firmware posta <c>device_is_alive</c> nessa grafia. Com
    /// <see langword="false"/> só o caminho informado é mapeado e o singular responde 404. Lida uma vez, na chamada de
    /// <c>MapControlIdMonitor</c>.
    /// </summary>
    public bool MapSingularAlias { get; set; } = true;
}
