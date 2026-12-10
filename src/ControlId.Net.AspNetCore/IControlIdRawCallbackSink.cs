using System;
using System.Threading;
using System.Threading.Tasks;

namespace ControlId.AspNetCore;

/// <summary>
/// Recebe o corpo bruto de todo callback que chega às rotas do pacote (<c>MapControlIdOnline</c>,
/// <c>MapControlIdMonitor</c> e <c>MapControlIdPush</c>), para quem precisa gravar o que o equipamento enviou antes de
/// qualquer interpretação. Registre com <c>services.AddControlIdRawCallbackSink&lt;TSink&gt;()</c>.
/// </summary>
/// <remarks>
/// <para>
/// Diferente do <see cref="IControlIdCallbackObserver"/>, o gancho recebe os bytes exatos (sem máscara nem redação), roda
/// <b>antes</b> da autenticação dos callbacks (401), do limite de tamanho (413), da lista de equipamentos (403) e do
/// <c>Parse</c>, inclusive para requisições que serão rejeitadas depois, e é <b>aguardado sem prazo</b>: a resposta só
/// segue quando <see cref="OnReceivedAsync"/> termina (ou a requisição é abortada pelo cliente).
/// </para>
/// <para>
/// O sink é resolvido a cada requisição (pode ser scoped). Como o corpo é entregue sem máscara, trate-o como dado
/// sensível: não o escreva em logs comuns.
/// </para>
/// <para>
/// Uma exceção lançada pelo gancho é registrada em log (2017 e 2018) e não altera a resposta ao equipamento. Sem sink
/// registrado, as rotas se comportam como sempre.
/// </para>
/// </remarks>
public interface IControlIdRawCallbackSink
{
    /// <summary>Chamado assim que o callback chega, antes de qualquer verificação ou interpretação.</summary>
    /// <param name="request">Cópia da requisição, com o corpo exato.</param>
    /// <param name="cancellationToken">Cancelado quando o cliente aborta a requisição.</param>
    Task OnReceivedAsync(ControlIdRawRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Chamado quando o processamento da requisição lança uma exceção (o pipeline que segue o gancho, incluindo os
    /// handlers da aplicação). A exceção segue o seu caminho normal depois desta chamada.
    /// </summary>
    /// <param name="request">A mesma cópia entregue a <see cref="OnReceivedAsync"/>.</param>
    /// <param name="exception">A exceção lançada.</param>
    /// <param name="cancellationToken">Cancelado quando o cliente aborta a requisição.</param>
    Task OnFailedAsync(ControlIdRawRequest request, Exception exception, CancellationToken cancellationToken);
}
