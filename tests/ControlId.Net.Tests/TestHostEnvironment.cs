#if NET
using System.Runtime.CompilerServices;

namespace ControlId.Tests;

/// <summary>
/// Os testes de endpoint sobem muitos <c>WebApplication</c> no mesmo processo, e cada um, por padrão, liga um
/// <c>FileSystemWatcher</c> para recarregar o appsettings. No Linux do CI isso estoura o limite de 128 instâncias de
/// inotify (IOException em PhysicalFilesWatcher). Os testes não recarregam configuração: desliga o reload e, por
/// garantia, troca o watcher por polling.
/// </summary>
internal static class TestHostEnvironment
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        Environment.SetEnvironmentVariable("DOTNET_hostBuilder__reloadConfigOnChange", "false");
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "true");
    }
}
#endif
