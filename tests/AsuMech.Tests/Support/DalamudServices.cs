using System.Reflection;
using System.Runtime.CompilerServices;
using AsuMech.Multiplayer;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace AsuMech.Tests;

// Code under test reaches Dalamud through Plugin's services (logging, saving, chat), which only
// Dalamud fills in. Null-object stand-ins let that code run outside the game.
[SetUpFixture]
public sealed class DalamudServices
{
    [OneTimeSetUp]
    public void InstallNullServices()
    {
        Install(nameof(Plugin.Log), DispatchProxy.Create<IPluginLog, NullService>());
        // Read once: without the plugin's file its build is "unknown", which matches any other.
        Install(nameof(Plugin.PluginInterface), DispatchProxy.Create<IDalamudPluginInterface, PluginOnDisk>());
        RuntimeHelpers.RunClassConstructor(typeof(PluginBuildInfo).TypeHandle);
        Install(nameof(Plugin.PluginInterface), DispatchProxy.Create<IDalamudPluginInterface, NullService>());
        Install(nameof(Plugin.ChatGui), DispatchProxy.Create<IChatGui, NullService>());
        Install(nameof(Plugin.ToastGui), DispatchProxy.Create<IToastGui, NullService>());
    }

    internal static void Install(string property, object? service)
        => typeof(Plugin).GetProperty(property, BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, service);

    public class PluginOnDisk : NullService
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == $"get_{nameof(IDalamudPluginInterface.AssemblyLocation)}"
                ? new FileInfo(typeof(Plugin).Assembly.Location)
                : base.Invoke(method, args);
    }

    public class NullService : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method is { ReturnType.IsValueType: true } && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
    }
}
