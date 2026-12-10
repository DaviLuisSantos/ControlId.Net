using System;
using System.Buffers;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ControlId.AspNetCore.Internal;

/// <summary>
/// Envolve o delegate de cada rota de callback e entrega a requisição ao <see cref="IControlIdRawCallbackSink"/>
/// registrado, antes de qualquer verificação (token, limite, equipamento, <c>Parse</c>). Pendura-se na rota por uma
/// convenção final do grupo (<see cref="CallbackGuard.AddRouteState"/>): só vê as rotas do pacote e a aplicação não
/// precisa chamar nenhum <c>UseXxx</c>.
/// </summary>
/// <remarks>
/// O corpo é lido até <see cref="ControlIdCallbackOptions.MaxRequestBodySize"/> + 1 byte (o suficiente para a rota saber
/// que passou do limite e responder 413) e depois recolocado em <see cref="HttpRequest.Body"/>, de modo que o resto do
/// pipeline o lê normalmente. Acima do limite o gancho recebe só esse prefixo: nunca se lê um corpo sem limite.
/// </remarks>
internal static class RawCallbackMiddleware
{
    private const string LoggerCategory = "ControlId.AspNetCore";
    private const int ChunkSize = 16 * 1024;
    private static readonly object ItemKey = new();

    /// <summary>A requisição entregue ao gancho (para os handlers chamarem <c>OnFailedAsync</c> com a mesma cópia).</summary>
    public static ControlIdRawRequest? GetRequest(HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) ? value as ControlIdRawRequest : null;

    public static RequestDelegate Wrap(RequestDelegate next) => async context =>
    {
        var sink = context.RequestServices.GetService<IControlIdRawCallbackSink>();
        if (sink is null)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        var request = await CaptureAsync(context).ConfigureAwait(false);
        context.Items[ItemKey] = request;
        var logger = CallbackGuard.GetLogger(context, LoggerCategory);
        var aborted = context.RequestAborted;
        var sinkType = sink.GetType().FullName ?? sink.GetType().Name;

        try
        {
            await (sink.OnReceivedAsync(request, aborted) ?? Task.CompletedTask).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.RawCallbackSinkReceivedFailed(logger, ex, sinkType, request.Path);
        }

        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (!(ex is OperationCanceledException && aborted.IsCancellationRequested))
            {
                try
                {
                    await (sink.OnFailedAsync(request, ex, aborted) ?? Task.CompletedTask).ConfigureAwait(false);
                }
                catch (Exception sinkEx)
                {
                    Log.RawCallbackSinkFailedFailed(logger, sinkEx, sinkType, request.Path);
                }
            }

            throw;
        }
    };

    private static async Task<ControlIdRawRequest> CaptureAsync(HttpContext context)
    {
        var http = context.Request;
        var limit = (context.RequestServices.GetService<IOptions<ControlIdCallbackOptions>>()?.Value
            ?? new ControlIdCallbackOptions()).MaxRequestBodySize;

        // Lê no máximo limite + 1 byte; o servidor não precisa aceitar mais do que isso.
        var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false } && (sizeFeature.MaxRequestBodySize is null || sizeFeature.MaxRequestBodySize > limit + 1))
        {
            sizeFeature.MaxRequestBodySize = limit + 1;
        }

        var capacity = http.ContentLength is { } length && length <= limit ? (int)length : 0;
        using var buffer = new MemoryStream(capacity);
        var chunk = ArrayPool<byte>.Shared.Rent(ChunkSize);
        BadHttpRequestException? serverLimit = null;
        try
        {
            while (buffer.Length <= limit)
            {
                var wanted = (int)Math.Min(chunk.Length, limit - buffer.Length + 1);
                var read = await http.Body.ReadAsync(chunk.AsMemory(0, wanted), context.RequestAborted).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                buffer.Write(chunk, 0, read);
            }
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            // O servidor tem um limite menor que o das rotas: o gancho recebe o que chegou e o pipeline recebe o mesmo 413.
            serverLimit = ex;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }

        var body = buffer.ToArray();
        http.Body = new ReplayStream(body, serverLimit);
        return new ControlIdRawRequest(
            http.Path.Value ?? string.Empty,
            http.QueryString.Value ?? string.Empty,
            http.ContentType,
            body,
            context.Connection.RemoteIpAddress?.ToString());
    }

    /// <summary>Devolve os bytes já lidos e, se o servidor recusou o resto (413), repete a recusa no fim.</summary>
    private sealed class ReplayStream : Stream
    {
        private readonly byte[] _bytes;
        private readonly BadHttpRequestException? _failure;
        private int _position;

        public ReplayStream(byte[] bytes, BadHttpRequestException? failure)
        {
            _bytes = bytes;
            _failure = failure;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            var available = _bytes.Length - _position;
            if (available == 0)
            {
                return _failure is null ? 0 : throw _failure;
            }

            var count = Math.Min(available, buffer.Length);
            _bytes.AsSpan(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            Task.FromResult(Read(buffer.AsSpan(offset, count)));

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            new(Read(buffer.Span));

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
