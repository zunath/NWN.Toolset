using Nwn.Toolset.Avalonia.Fields;

namespace Nwn.Toolset.Avalonia.Tests.Support;

internal sealed class FakeScriptHost : IScriptSlotHost
{
    public bool ScriptExists(string resRef) => true;

    public void OpenScript(string resRef)
    {
    }

    public Task<string?> PickScriptAsync(string current) => Task.FromResult<string?>(null);
}
