namespace CloudTranslator.Domain;

/// <summary>Cloud of origin for a translation run.</summary>
public enum SourceCloud
{
    Aws,
    Gcp
}

/// <summary>Lifecycle state of a translation run.</summary>
public enum RunStatus
{
    Pending,
    Running,
    Completed,
    Failed
}

/// <summary>What kind of source artifact the user submitted.</summary>
public enum SourceArtifactKind
{
    Terraform,
    Kubernetes,
    Prose,
    Diagram
}

/// <summary>Layer a service mapping row belongs to.</summary>
public enum MappingLayer
{
    Compute,
    Data,
    Networking,
    Identity,
    Observability
}

/// <summary>Whether a cost breakdown row is per model deployment or per agent.</summary>
public enum CostBreakdownKind
{
    Model,
    Agent,
    Search
}
