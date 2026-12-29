using System;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace FinCore365.Plugins.Tests.Fakes
{
    /// <summary>Just enough of the Dataverse pipeline to run one plugin in memory.</summary>
    public sealed class FakePluginHost : IServiceProvider, IOrganizationServiceFactory, ITracingService
    {
        public FakePluginContext Context { get; } = new FakePluginContext();
        public FakeOrganizationService Service { get; } = new FakeOrganizationService();
        public List<string> TraceLog { get; } = new List<string>();
        public Guid? LastServiceUserId { get; private set; } = Guid.NewGuid();

        public static FakePluginHost For(string message, int stage, Entity target, Entity preImage = null)
        {
            var host = new FakePluginHost();
            host.Context.MessageName = message;
            host.Context.Stage = stage;
            host.Context.PrimaryEntityName = target.LogicalName;
            host.Context.PrimaryEntityId = target.Id;
            host.Context.InputParameters["Target"] = target;
            if (preImage != null) host.Context.PreEntityImages["PreImage"] = preImage;
            return host;
        }

        public void Run(IPlugin plugin) => plugin.Execute(this);

        public object GetService(Type type)
        {
            if (type == typeof(IPluginExecutionContext)) return Context;
            if (type == typeof(IOrganizationServiceFactory) || type == typeof(ITracingService)) return this;
            return null;
        }

        public IOrganizationService CreateOrganizationService(Guid? userId)
        {
            LastServiceUserId = userId;
            return Service;
        }

        public void Trace(string format, params object[] args) => TraceLog.Add(string.Format(format, args));
    }

    public sealed class FakeOrganizationService : IOrganizationService
    {
        public List<QueryExpression> Queries { get; } = new List<QueryExpression>();
        public Func<QueryExpression, EntityCollection> OnQuery { get; set; } = q => new EntityCollection();

        public EntityCollection RetrieveMultiple(QueryBase query)
        {
            var expression = (QueryExpression)query;
            Queries.Add(expression);
            return OnQuery(expression);
        }

        // Anything a plugin is not expected to call fails the test.
        public List<Entity> Created { get; } = new List<Entity>(); public Guid Create(Entity entity) { Created.Add(entity); return Guid.NewGuid(); }
        // Retrieve and Update fail by default; a test opts in by setting OnRetrieve or AllowUpdates.
        public Func<string, Guid, Entity> OnRetrieve { get; set; } = (name, id) => throw new NotSupportedException();
        public Entity Retrieve(string entityName, Guid id, ColumnSet columnSet) => OnRetrieve(entityName, id);
        public bool AllowUpdates { get; set; }
        public List<Entity> Updated { get; } = new List<Entity>();
        public void Update(Entity entity)
        {
            if (!AllowUpdates) throw new NotSupportedException();
            Updated.Add(entity);
        }
        public void Delete(string entityName, Guid id) => throw new NotSupportedException();
        public OrganizationResponse Execute(OrganizationRequest request) => throw new NotSupportedException();
        public void Associate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();
        public void Disassociate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();
    }

    public sealed class FakePluginContext : IPluginExecutionContext
    {
        public int Stage { get; set; }
        public IPluginExecutionContext ParentContext { get; set; }
        public int Mode { get; set; }
        public int IsolationMode { get; set; } = 2;
        public int Depth { get; set; } = 1;
        public string MessageName { get; set; }
        public string PrimaryEntityName { get; set; }
        public Guid? RequestId { get; set; }
        public string SecondaryEntityName { get; set; } = "none";
        public ParameterCollection InputParameters { get; } = new ParameterCollection();
        public ParameterCollection OutputParameters { get; } = new ParameterCollection();
        public ParameterCollection SharedVariables { get; } = new ParameterCollection();
        public Guid UserId { get; set; } = Guid.NewGuid();
        public Guid InitiatingUserId { get; set; } = Guid.NewGuid();
        public Guid BusinessUnitId { get; set; }
        public Guid OrganizationId { get; set; }
        public string OrganizationName { get; set; } = "fake";
        public Guid PrimaryEntityId { get; set; }
        public EntityImageCollection PreEntityImages { get; } = new EntityImageCollection();
        public EntityImageCollection PostEntityImages { get; } = new EntityImageCollection();
        public EntityReference OwningExtension { get; set; }
        public Guid CorrelationId { get; set; } = Guid.NewGuid();
        public bool IsExecutingOffline { get; set; }
        public bool IsOfflinePlayback { get; set; }
        public bool IsInTransaction { get; set; }
        public Guid OperationId { get; set; }
        public DateTime OperationCreatedOn { get; set; }
    }
}
