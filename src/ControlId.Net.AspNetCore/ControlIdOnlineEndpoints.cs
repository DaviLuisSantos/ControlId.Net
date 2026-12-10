using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ControlId.Access;
using ControlId.Access.Online;
using ControlId.AspNetCore;
using ControlId.AspNetCore.Internal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Microsoft.AspNetCore.Builder;

/// <summary>Rotas que o equipamento chama no modo online (Pro/Enterprise).</summary>
public static class ControlIdOnlineEndpointRouteBuilderExtensions
{
    private const string LoggerCategory = "ControlId.AspNetCore.Online";

    /// <summary>
    /// Mapeia as rotas do modo online em <paramref name="prefix"/>, que deve corresponder ao caminho do
    /// <see cref="OnlineModeConfiguration.ServerAddress"/> (ex.: <c>"/api"</c> para <c>http://servidor:5000/api</c>):
    /// <list type="bullet">
    /// <item>eventos de identificação (<c>new_user_identified</c>, <c>new_card</c>, <c>new_qrcode</c>, <c>new_uhf_tag</c>,
    /// <c>new_user_id_and_password</c>, <c>new_biometric_image</c>, <c>new_biometric_template</c>, <c>new_pin</c>,
    /// <c>new_face_template</c>) → <see cref="IOnlineAccessHandler.AuthorizeAsync"/>;</item>
    /// <item><c>new_rex_log</c> → <see cref="IOnlineAccessHandler.OnExitButtonAsync"/>;</item>
    /// <item>resultados do cadastro remoto (<c>card_create</c>, <c>face_create</c>, <c>fingerprint_create</c>,
    /// <c>template_create</c>, <c>pin_create</c>, <c>password_create</c>, <c>face_template_create</c>, <c>tag_create</c>) →
    /// <see cref="IOnlineAccessHandler.OnRemoteEnrollAsync"/>;</item>
    /// <item><c>new_user_enrolled</c> (autocadastro facial no equipamento) → <see cref="IOnlineAccessHandler.OnKioskEnrollmentAsync"/>;</item>
    /// <item><c>GET user_get_image</c> → <see cref="IOnlineAccessHandler.GetUserImageAsync"/>;</item>
    /// <item><c>device_is_alive</c> e <c>session_is_valid</c> (GET ou POST) → 200, para o equipamento sair da contingência.</item>
    /// </list>
    /// Na identificação, exceção do handler, retorno <see langword="null"/>, prazo vencido
    /// (<see cref="ControlIdOnlineOptions.DecisionTimeout"/>) ou requisição que não pode ser interpretada nunca resultam em 500:
    /// o equipamento recebe 200 com a <see cref="ControlIdOnlineOptions.FallbackAuthorization"/>.
    /// As rotas são fechadas por padrão (401): encadeie <c>RequireControlIdToken</c> no grupo devolvido ou, só em rede isolada,
    /// <c>AllowAnonymousControlIdCallbacks()</c>. No cadastro remoto e no <c>new_rex_log</c>, o <c>device_id</c> da query e o do
    /// corpo precisam coincidir (senão, 403).
    /// </summary>
    /// <exception cref="InvalidOperationException">Nenhum <see cref="IOnlineAccessHandler"/> registrado (falta <c>services.AddControlIdOnline(...)</c>).</exception>
    public static RouteGroupBuilder MapControlIdOnline(this IEndpointRouteBuilder endpoints, string prefix = "/")
    {
        if (endpoints is null)
        {
            throw new ArgumentNullException(nameof(endpoints));
        }

        CallbackGuard.EnsureRegistered(
            endpoints,
            typeof(IOnlineAccessHandler),
            "Nenhum IOnlineAccessHandler registrado: chame services.AddControlIdOnline(...) antes de MapControlIdOnline().");

        var mapOptions = endpoints.ServiceProvider.GetService<IOptions<ControlIdOnlineOptions>>()?.Value
            ?? new ControlIdOnlineOptions();
        var enabled = EnabledRouteSet(mapOptions.EnabledRoutes);
        var group = endpoints.MapGroup("/" + prefix.Trim('/'));
        foreach (var endpoint in OnlineEvents.IdentificationEndpoints.Where(e => enabled is null || enabled.Contains(e)))
        {
            group.MapPost(endpoint + ".fcgi", Measure(context => HandleIdentificationAsync(context, null)));
        }

        // Rotas extras (ControlIdOnlineOptions.AdditionalIdentificationRoutes): mesmo tratamento, lidas como new_user_identified.
        var extraRoutes = mapOptions.AdditionalIdentificationRoutes;
        foreach (var route in extraRoutes.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim().Trim('/')).Distinct(StringComparer.Ordinal))
        {
            group.MapPost(route, Measure(context => HandleIdentificationAsync(context, ExtraRouteEvent)));
        }

        foreach (var endpoint in OnlineEvents.EnrollEndpoints.Where(e => enabled is null || enabled.Contains(e)))
        {
            group.MapPost(endpoint + ".fcgi", Measure(HandleEnrollAsync));
        }

        if (enabled is null || enabled.Contains("new_rex_log"))
        {
            group.MapPost("new_rex_log.fcgi", Measure(HandleExitButtonAsync));
        }

        if (enabled is null || enabled.Contains("new_user_enrolled"))
        {
            group.MapPost("new_user_enrolled.fcgi", Measure(HandleKioskEnrollmentAsync));
        }

        if (enabled is null || enabled.Contains("user_get_image"))
        {
            group.MapGet("user_get_image.fcgi", Measure(HandleUserImageAsync));
        }

        if (enabled is null || enabled.Contains("device_is_alive"))
        {
            group.MapMethods("device_is_alive.fcgi", AliveMethods, Measure(HandleAliveAsync));
        }

        if (enabled is null || enabled.Contains("session_is_valid"))
        {
            group.MapMethods("session_is_valid.fcgi", AliveMethods, Measure(HandleSessionValidAsync));
        }

        CallbackGuard.AddRouteState(group);
        return group;
    }

    private static readonly string[] FixedRoutes =
    {
        "new_rex_log", "new_user_enrolled", "user_get_image", "device_is_alive", "session_is_valid",
    };

    /// <summary>Conjunto de <c>EnabledRoutes</c> normalizado (sem <c>.fcgi</c>, sem caixa); <see langword="null"/> = todas.</summary>
    private static HashSet<string>? EnabledRouteSet(IReadOnlyCollection<string>? names)
    {
        if (names is null)
        {
            return null;
        }

        var known = new HashSet<string>(
            OnlineEvents.IdentificationEndpoints.Concat(OnlineEvents.EnrollEndpoints).Concat(FixedRoutes), StringComparer.OrdinalIgnoreCase);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in names)
        {
            var name = (raw ?? string.Empty).Trim().Trim('/');
            if (name.EndsWith(".fcgi", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - ".fcgi".Length);
            }

            if (!known.Contains(name))
            {
                throw new InvalidOperationException(
                    $"ControlIdOnlineOptions.EnabledRoutes: rota desconhecida '{raw}'. Nomes válidos: {string.Join(", ", known.OrderBy(n => n, StringComparer.Ordinal))}.");
            }

            set.Add(name);
        }

        return set;
    }

    // O firmware chama esses dois endpoints em GET ou POST; as duas formas seguem a mesma regra de token.
    private static readonly string[] AliveMethods = { "GET", "POST" };

    // Nome com que as rotas extras são lidas (ControlIdOnlineOptions.AdditionalIdentificationRoutes).
    private const string ExtraRouteEvent = "new_user_identified";

    private static RequestDelegate Measure(RequestDelegate handler) =>
        CallbackTelemetry.Measure(CallbackTelemetry.Online, context =>
        {
            if (GetOnlineOptions(context).NoCacheHeaders)
            {
                var headers = context.Response.Headers;
                headers.CacheControl = "no-store";

                // Connection é proibido em HTTP/2 e HTTP/3.
                if (HttpProtocol.IsHttp10(context.Request.Protocol) || HttpProtocol.IsHttp11(context.Request.Protocol))
                {
                    headers.Connection = "close";
                }
            }

            return handler(context);
        });

    private static async Task HandleAliveAsync(HttpContext context)
    {
        var deviceId = QueryDeviceId(context);
        if (CallbackGuard.Authorize(context, deviceId, LoggerCategory) && CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            Touch(context, deviceId);
            context.Response.StatusCode = StatusCodes.Status200OK;
            var body = GetOnlineOptions(context).DeviceIsAliveGetBody;
            if (body is not null && HttpMethods.IsGet(context.Request.Method))
            {
                context.Response.ContentType = "text/plain";
                await context.Response.WriteAsync(body, context.RequestAborted).ConfigureAwait(false);
            }
        }
    }

    private static async Task HandleSessionValidAsync(HttpContext context)
    {
        var deviceId = QueryDeviceId(context);
        if (!CallbackGuard.Authorize(context, deviceId, LoggerCategory) || !CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            return;
        }

        Touch(context, deviceId);

        // Usado pelo equipamento para testar a comunicação; a documentação não define o corpo da resposta.
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("""{"session_is_valid":true}""", context.RequestAborted).ConfigureAwait(false);
    }

    private static long? QueryDeviceId(HttpContext context) =>
        long.TryParse(context.Request.Query["device_id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;

    private static void Touch(HttpContext context, long? deviceId)
    {
        if (deviceId is { } id)
        {
            CallbackGuard.RecordContact(context, id, DeviceContactSource.Online);
        }
    }

    private static async Task HandleIdentificationAsync(HttpContext context, string? parseAs)
    {
        var endpoint = parseAs ?? context.Request.Path.Value ?? string.Empty;
        var queryDeviceId = QueryDeviceId(context);

        // Token único ou rota anônima/fechada: decide antes de ler o corpo. Token por equipamento: o device_id pode estar no formulário.
        var authorizeFirst = !CallbackGuard.NeedsBodyToAuthorize(context);
        if (authorizeFirst && !CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
        {
            return;
        }

        var bytes = await CallbackGuard.ReadBodyAsync(context, LoggerCategory).ConfigureAwait(false);
        if (bytes is null)
        {
            return;
        }

        await CallbackObservation.NotifyBeforeParseAsync(
            context, ControlIdCallbackKind.Online, authorizeFirst, queryDeviceId, bytes).ConfigureAwait(false);

        var options = GetOnlineOptions(context);
        OnlineIdentificationEvent? identification;
        Exception? parseError = null;
        try
        {
            identification = await ParseIdentificationAsync(context, endpoint, bytes, options).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            identification = null;
            parseError = ex;
        }

        if (identification is null)
        {
            // Requisição que não deu para interpretar: o token e a lista de equipamentos ainda valem, com o device_id da query.
            if ((!authorizeFirst && !CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
                || !CallbackGuard.IsKnownDevice(context, queryDeviceId, LoggerCategory))
            {
                return;
            }

            // Corpo que não dá para interpretar ainda é observado, mas só depois de o token e o equipamento serem aceitos.
            await CallbackObservation.NotifyAsync(
                context, ControlIdCallbackKind.Online, queryDeviceId, bytes).ConfigureAwait(false);

            Touch(context, queryDeviceId);
            await NotifyFailureAsync(context, parseError).ConfigureAwait(false);
            await WriteFallbackAsync(context, options, CallbackTelemetry.FallbackException, parseError, queryDeviceId).ConfigureAwait(false);
            return;
        }

        if (!authorizeFirst && !CallbackGuard.Authorize(context, identification.DeviceId, LoggerCategory))
        {
            return;
        }

        if (!CallbackGuard.IsKnownDevice(context, identification.DeviceId, LoggerCategory))
        {
            return;
        }

        // Quem não pôde ser observado antes do Parse é observado aqui, antes do handler.
        await CallbackObservation.NotifyAsync(
            context,
            ControlIdCallbackKind.Online,
            identification.DeviceId ?? queryDeviceId,
            bytes).ConfigureAwait(false);

        Touch(context, identification.DeviceId);
        var (authorization, reason, error) = await DecideAsync(context, identification, options).ConfigureAwait(false);
        if (authorization is null)
        {
            // Só a exceção do handler é falha; null e prazo vencido são fallback sem exceção.
            await NotifyFailureAsync(context, reason == CallbackTelemetry.FallbackException ? error : null).ConfigureAwait(false);
            await WriteFallbackAsync(context, options, reason!, error, identification.DeviceId).ConfigureAwait(false);
            return;
        }

        await WriteAuthorizationAsync(context, authorization).ConfigureAwait(false);
    }

    /// <summary>
    /// Entrega ao <see cref="IControlIdRawCallbackSink"/> (se houver) uma falha que a rota tratou sozinha, pois não escapa
    /// para o <c>RawCallbackMiddleware</c>, que só vê as exceções que escapam. Falha do próprio sink é só registrada.
    /// </summary>
    private static async Task NotifyFailureAsync(HttpContext context, Exception? error)
    {
        if (error is null)
        {
            return;
        }

        var sink = context.RequestServices.GetService<IControlIdRawCallbackSink>();
        var request = RawCallbackMiddleware.GetRequest(context);
        if (sink is null || request is null)
        {
            return;
        }

        try
        {
            await (sink.OnFailedAsync(request, error, context.RequestAborted) ?? Task.CompletedTask).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception sinkEx)
        {
            Log.RawCallbackSinkFailedOnHandledFailure(GetLogger(context), sinkEx, sink.GetType().FullName ?? sink.GetType().Name, request.Path);
        }
    }

    private static async Task<OnlineIdentificationEvent?> ParseIdentificationAsync(
        HttpContext context, string endpoint, byte[] bytes, ControlIdOnlineOptions options)
    {
        var values = context.Request.Query.Select(q => new KeyValuePair<string, string>(q.Key, q.Value.ToString())).ToList();
        byte[]? body = null;
        if (options.ParseFormWithoutContentType
            && string.IsNullOrWhiteSpace(context.Request.ContentType)
            && MonitorForm.LooksLikeForm(bytes))
        {
            context.Request.ContentType = "application/x-www-form-urlencoded";
        }

        if (context.Request.HasFormContentType)
        {
            // O corpo já foi lido com limite; o formulário é interpretado a partir da cópia em memória.
            context.Request.Body = new MemoryStream(bytes, writable: false);
            var form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
            values.AddRange(form.Select(f => new KeyValuePair<string, string>(f.Key, f.Value.ToString())));
        }
        else
        {
            // Biometria: parâmetros na query e a imagem/template no corpo (application/octet-stream).
            body = bytes;
        }

        return OnlineEvents.Parse(endpoint, values, body, CallbackBody.ToText(bytes));
    }

    /// <summary>
    /// Chama o handler com o prazo de <see cref="ControlIdOnlineOptions.DecisionTimeout"/>. Sem autorização (<c>null</c>), o
    /// motivo diz por quê. O cancelamento da própria requisição (equipamento desistiu) não é falha do handler e segue adiante.
    /// </summary>
    private static async Task<(OnlineAuthorization? Authorization, string? Reason, Exception? Error)> DecideAsync(
        HttpContext context, OnlineIdentificationEvent identification, ControlIdOnlineOptions options)
    {
        using var decisionCts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        Task<OnlineAuthorization> decision;
        try
        {
            var handler = GetHandler(context);
            var token = decisionCts.Token;
            decision = CallbackTelemetry.MeasureHandlerAsync(
                CallbackTelemetry.Online, () => handler.AuthorizeAsync(identification, token));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, CallbackTelemetry.FallbackException, ex);
        }

        if (options.DecisionTimeout != Timeout.InfiniteTimeSpan)
        {
            using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            var delay = Task.Delay(options.DecisionTimeout, delayCts.Token);
            var first = await Task.WhenAny(decision, delay).ConfigureAwait(false);
            if (!ReferenceEquals(first, decision))
            {
                context.RequestAborted.ThrowIfCancellationRequested();

                // Prazo vencido: cancela o token do handler e não deixa uma falha tardia dele ficar sem observador.
                decisionCts.Cancel();
                _ = decision.ContinueWith(
                    static t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
                return (null, CallbackTelemetry.FallbackTimeout, null);
            }

            delayCts.Cancel();
        }

        try
        {
            OnlineAuthorization? authorization = await decision.ConfigureAwait(false);
            return authorization is null
                ? (null, CallbackTelemetry.FallbackNull, null)
                : (authorization, null, null);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (null, CallbackTelemetry.FallbackException, ex);
        }
    }

    private static async Task WriteFallbackAsync(
        HttpContext context, ControlIdOnlineOptions options, string reason, Exception? error, long? deviceId)
    {
        CallbackTelemetry.RecordOnlineFallback(reason);
        Log.OnlineFallback(GetLogger(context), error, deviceId, reason);
        await WriteAuthorizationAsync(context, options.FallbackAuthorization).ConfigureAwait(false);
    }

    private static async Task WriteAuthorizationAsync(HttpContext context, OnlineAuthorization authorization)
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = GetOnlineOptions(context).IdentificationResponseCharset
            ? "application/json; charset=utf-8"
            : "application/json";
        await context.Response.WriteAsync(authorization.ToResponseJson(), Encoding.UTF8, context.RequestAborted).ConfigureAwait(false);
    }

    private static ControlIdOnlineOptions GetOnlineOptions(HttpContext context) =>
        context.RequestServices.GetService<IOptions<ControlIdOnlineOptions>>()?.Value ?? new ControlIdOnlineOptions();

    private static async Task HandleEnrollAsync(HttpContext context)
    {
        var endpoint = context.Request.Path.Value ?? string.Empty;
        var queryDeviceId = QueryDeviceId(context);
        var authorizeFirst = !CallbackGuard.NeedsBodyToAuthorize(context);
        if (authorizeFirst && !CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
        {
            return;
        }

        var bytes = await CallbackGuard.ReadBodyAsync(context, LoggerCategory).ConfigureAwait(false);
        if (bytes is null)
        {
            return;
        }

        await CallbackObservation.NotifyBeforeParseAsync(
            context, ControlIdCallbackKind.Online, authorizeFirst, queryDeviceId, bytes).ConfigureAwait(false);

        OnlineEnrollEvent enrollment;
        try
        {
            enrollment = OnlineEvents.ParseEnroll(endpoint, CallbackBody.ToText(bytes))!;
        }
        catch (ControlId.ControlIdException ex)
        {
            if (authorizeFirst || CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
            {
                // Corpo inválido continua observado, mas nunca para um equipamento recusado; a resposta segue 400.
                if (CallbackGuard.IsKnownDevice(context, queryDeviceId, LoggerCategory))
                {
                    await CallbackObservation.NotifyAsync(
                        context, ControlIdCallbackKind.Online, queryDeviceId, bytes).ConfigureAwait(false);
                }

                Log.InvalidEnrollResult(GetLogger(context), ex, endpoint);
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
            }

            return;
        }

        // O token autentica um equipamento; o cadastro entregue precisa ser dele.
        var bodyDeviceId = enrollment.Result.DeviceId;
        var deviceId = queryDeviceId ?? bodyDeviceId;
        if (!authorizeFirst && !CallbackGuard.Authorize(context, deviceId, LoggerCategory))
        {
            return;
        }

        if (!CallbackGuard.SameDevice(context, queryDeviceId, bodyDeviceId, LoggerCategory)
            || !CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            return;
        }

        // Quem não pôde ser observado antes do Parse é observado aqui, antes do handler.
        await CallbackObservation.NotifyAsync(
            context, ControlIdCallbackKind.Online, deviceId, bytes).ConfigureAwait(false);

        Touch(context, deviceId);
        var handler = GetHandler(context);
        await CallbackTelemetry.MeasureHandlerAsync(
            CallbackTelemetry.Online, () => handler.OnRemoteEnrollAsync(enrollment, context.RequestAborted)).ConfigureAwait(false);

        // A documentação define essas rotas sem retorno.
        context.Response.StatusCode = StatusCodes.Status200OK;
    }

    private static async Task HandleKioskEnrollmentAsync(HttpContext context)
    {
        var endpoint = context.Request.Path.Value ?? string.Empty;
        var queryDeviceId = QueryDeviceId(context);
        var authorizeFirst = !CallbackGuard.NeedsBodyToAuthorize(context);
        if (authorizeFirst && !CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
        {
            return;
        }

        var bytes = await CallbackGuard.ReadBodyAsync(context, LoggerCategory).ConfigureAwait(false);
        if (bytes is null)
        {
            return;
        }

        await CallbackObservation.NotifyBeforeParseAsync(
            context, ControlIdCallbackKind.Online, authorizeFirst, queryDeviceId, bytes).ConfigureAwait(false);

        KioskEnrollmentEvent enrollment;
        try
        {
            enrollment = OnlineEvents.ParseKioskEnrollment(CallbackBody.ToText(bytes));
        }
        catch (ControlId.ControlIdException ex)
        {
            if (authorizeFirst || CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
            {
                // Corpo inválido continua observado, mas nunca para um equipamento recusado; a resposta segue 400.
                if (CallbackGuard.IsKnownDevice(context, queryDeviceId, LoggerCategory))
                {
                    await CallbackObservation.NotifyAsync(
                        context, ControlIdCallbackKind.Online, queryDeviceId, bytes).ConfigureAwait(false);
                }

                Log.InvalidEnrollResult(GetLogger(context), ex, endpoint);
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
            }

            return;
        }

        // O token autentica um equipamento; o cadastro entregue precisa ser dele.
        var bodyDeviceId = enrollment.DeviceId;
        var deviceId = queryDeviceId ?? bodyDeviceId;
        if (!authorizeFirst && !CallbackGuard.Authorize(context, deviceId, LoggerCategory))
        {
            return;
        }

        if (!CallbackGuard.SameDevice(context, queryDeviceId, bodyDeviceId, LoggerCategory)
            || !CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            return;
        }

        // Quem não pôde ser observado antes do Parse é observado aqui, antes do handler.
        await CallbackObservation.NotifyAsync(
            context, ControlIdCallbackKind.Online, deviceId, bytes).ConfigureAwait(false);

        Touch(context, deviceId);
        var handler = GetHandler(context);
        await CallbackTelemetry.MeasureHandlerAsync(
            CallbackTelemetry.Online, () => handler.OnKioskEnrollmentAsync(enrollment, context.RequestAborted)).ConfigureAwait(false);

        // A documentação define a rota sem retorno.
        context.Response.StatusCode = StatusCodes.Status200OK;
    }

    private static async Task HandleExitButtonAsync(HttpContext context)
    {
        var queryDeviceId = QueryDeviceId(context);
        var authorizeFirst = !CallbackGuard.NeedsBodyToAuthorize(context);
        if (authorizeFirst && !CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
        {
            return;
        }

        var bytes = await CallbackGuard.ReadBodyAsync(context, LoggerCategory).ConfigureAwait(false);
        if (bytes is null)
        {
            return;
        }

        await CallbackObservation.NotifyBeforeParseAsync(
            context, ControlIdCallbackKind.Online, authorizeFirst, queryDeviceId, bytes).ConfigureAwait(false);

        ExitButtonEvent? exitButton;
        try
        {
            exitButton = JsonSerializer.Deserialize<ExitButtonEvent>(CallbackBody.ToText(bytes), JsonOptions);
        }
        catch (JsonException ex)
        {
            if (authorizeFirst || CallbackGuard.Authorize(context, queryDeviceId, LoggerCategory))
            {
                // Corpo inválido continua observado, mas nunca para um equipamento recusado; a resposta segue 400.
                if (CallbackGuard.IsKnownDevice(context, queryDeviceId, LoggerCategory))
                {
                    await CallbackObservation.NotifyAsync(
                        context, ControlIdCallbackKind.Online, queryDeviceId, bytes).ConfigureAwait(false);
                }

                Log.InvalidExitButton(GetLogger(context), ex);
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
            }

            return;
        }

        var bodyDeviceId = exitButton?.DeviceId;
        var deviceId = queryDeviceId ?? bodyDeviceId;
        if (!authorizeFirst && !CallbackGuard.Authorize(context, deviceId, LoggerCategory))
        {
            return;
        }

        if (!CallbackGuard.SameDevice(context, queryDeviceId, bodyDeviceId, LoggerCategory)
            || !CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            return;
        }

        // Quem não pôde ser observado antes do Parse é observado aqui, antes do handler.
        await CallbackObservation.NotifyAsync(
            context, ControlIdCallbackKind.Online, deviceId, bytes).ConfigureAwait(false);

        Touch(context, deviceId);
        var handler = GetHandler(context);
        await CallbackTelemetry.MeasureHandlerAsync(
            CallbackTelemetry.Online, () => handler.OnExitButtonAsync(exitButton ?? new ExitButtonEvent(), context.RequestAborted)).ConfigureAwait(false);
        context.Response.StatusCode = StatusCodes.Status200OK;
    }

    private static async Task HandleUserImageAsync(HttpContext context)
    {
        var deviceId = QueryDeviceId(context);
        if (!CallbackGuard.Authorize(context, deviceId, LoggerCategory) || !CallbackGuard.IsKnownDevice(context, deviceId, LoggerCategory))
        {
            return;
        }

        Touch(context, deviceId);
        if (!long.TryParse(context.Request.Query["user_id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId))
        {
            context.Response.StatusCode = GetOnlineOptions(context).TreatInvalidUserImageRequestAsNotFound
                ? GetOnlineOptions(context).UserImageNotFoundStatus
                : StatusCodes.Status400BadRequest;
            return;
        }

        var handler = GetHandler(context);
        var image = await CallbackTelemetry.MeasureHandlerAsync(
            CallbackTelemetry.Online, () => handler.GetUserImageAsync(userId, context.RequestAborted)).ConfigureAwait(false);
        if (image is null || image.Length == 0)
        {
            context.Response.StatusCode = GetOnlineOptions(context).UserImageNotFoundStatus;
            return;
        }

        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "application/octet-stream";
        await context.Response.Body.WriteAsync(image, context.RequestAborted).ConfigureAwait(false);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
    };

    private static IOnlineAccessHandler GetHandler(HttpContext context) =>
        context.RequestServices.GetService<IOnlineAccessHandler>()
        ?? throw new InvalidOperationException("Nenhum IOnlineAccessHandler registrado. Chame services.AddControlIdOnline<THandler>().");

    private static ILogger GetLogger(HttpContext context) => CallbackGuard.GetLogger(context, LoggerCategory);
}

/// <summary>Registro do handler do modo online.</summary>
public static class ControlIdOnlineServiceCollectionExtensions
{
    /// <summary>Registra as regras de acesso do modo online (scoped).</summary>
    public static IServiceCollection AddControlIdOnline<THandler>(this IServiceCollection services)
        where THandler : class, IOnlineAccessHandler
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.TryAddSingleton<DeviceContactTracker>();
        services.TryAddScoped<IOnlineAccessHandler, THandler>();
        return services;
    }

    /// <summary>Registra uma função como regra de acesso do modo online (sem botoeira nem fotos).</summary>
    public static IServiceCollection AddControlIdOnline(
        this IServiceCollection services, Func<OnlineIdentificationEvent, CancellationToken, Task<OnlineAuthorization>> authorize)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (authorize is null)
        {
            throw new ArgumentNullException(nameof(authorize));
        }

        services.TryAddSingleton<DeviceContactTracker>();
        services.TryAddSingleton<IOnlineAccessHandler>(new DelegateOnlineAccessHandler(authorize));
        return services;
    }

    private sealed class DelegateOnlineAccessHandler : IOnlineAccessHandler
    {
        private readonly Func<OnlineIdentificationEvent, CancellationToken, Task<OnlineAuthorization>> _authorize;

        public DelegateOnlineAccessHandler(Func<OnlineIdentificationEvent, CancellationToken, Task<OnlineAuthorization>> authorize) =>
            _authorize = authorize;

        public Task<OnlineAuthorization> AuthorizeAsync(OnlineIdentificationEvent identification, CancellationToken cancellationToken) =>
            _authorize(identification, cancellationToken);
    }
}
