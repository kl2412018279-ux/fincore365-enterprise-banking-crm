using System;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins
{
    public sealed class LocalPluginContext
    {
        private readonly IOrganizationServiceFactory _factory;
        private readonly ITracingService _tracing;

        public LocalPluginContext(IServiceProvider provider)
        {
            Context = (IPluginExecutionContext)provider.GetService(typeof(IPluginExecutionContext));
            _factory = (IOrganizationServiceFactory)provider.GetService(typeof(IOrganizationServiceFactory));
            _tracing = (ITracingService)provider.GetService(typeof(ITracingService));
        }

        public IPluginExecutionContext Context { get; }

        /// <summary>Runs as SYSTEM and bypasses the caller's security roles. Use deliberately.</summary>
        public IOrganizationService CreateSystemService() => _factory.CreateOrganizationService(null);

        public void Trace(string message) => _tracing?.Trace("{0}", message);

        /// <summary>The record being written. On Update it holds only the submitted columns.</summary>
        public Entity GetTarget(string expectedEntity)
        {
            if (Context.InputParameters.Contains("Target")
                && Context.InputParameters["Target"] is Entity target
                && target.LogicalName == expectedEntity)
            {
                return target;
            }
            return null;
        }

        public Entity GetPreImage(string alias) =>
            Context.PreEntityImages.Contains(alias) ? Context.PreEntityImages[alias] : null;
    }
}
