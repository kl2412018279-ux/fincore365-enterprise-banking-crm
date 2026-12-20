using System;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins
{
    /// <summary>
    /// Shared plumbing: resolves services, traces, and converts unexpected errors.
    /// Dataverse caches plugin instances, so plugins must hold no per-request state in fields.
    /// </summary>
    public abstract class PluginBase : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null) throw new ArgumentNullException(nameof(serviceProvider));

            var local = new LocalPluginContext(serviceProvider);
            var name = GetType().Name;
            local.Trace($"{name} start: {local.Context.MessageName} {local.Context.PrimaryEntityName}, " +
                        $"stage {local.Context.Stage}, depth {local.Context.Depth}");
            try
            {
                ExecutePlugin(local);
                local.Trace($"{name} completed");
            }
            catch (InvalidPluginExecutionException ex)
            {
                // A deliberate business-rule rejection: its message is written for the user.
                local.Trace($"{name} rejected: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                // Full detail goes to the trace log; the user sees a safe message.
                local.Trace($"{name} failed: {ex}");
                throw new InvalidPluginExecutionException(
                    "FinCore 365 could not process this record. Contact your administrator.", ex);
            }
        }

        protected abstract void ExecutePlugin(LocalPluginContext local);
    }
}
