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
}
