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
    Observability,
    Integration
}

/// <summary>Whether a cost breakdown row is per model deployment or per agent.</summary>
public enum CostBreakdownKind
{
    Model,
    Agent,
    Search
}

/// <summary>Which Azure value pillar a sales talking point belongs to.</summary>
public enum SalesCategory
{
    Value,
    Performance,
    Security,
    Ai,
    Hybrid,
    Ecosystem
}

/// <summary>Bucketed confidence band derived from <see cref="MigrationConfidence.Score"/>.</summary>
public enum ConfidenceBand
{
    Low,
    Medium,
    High,
    VeryHigh
}

/// <summary>Whether a confidence factor pushes the score up, leaves it flat, or pulls it down.</summary>
public enum ConfidenceFactorImpact
{
    Positive,
    Neutral,
    Risk
}

/// <summary>What kind of Microsoft Learn / Architecture Center asset a learn resource is.</summary>
public enum LearnResourceKind
{
    Doc,
    LearningPath,
    Reference,
    ArchitectureCenter,
    Tool,
    Sample
}

/// <summary>Lifecycle state of a single agent's contribution to a run.</summary>
public enum AgentActivityStatus
{
    Pending,
    Running,
    Completed,
    Skipped,
    Failed
}

/// <summary>What kind of message one agent sent to another inside a run.</summary>
public enum AgentMessageKind
{
    /// <summary>"Please do X" — orchestrator → specialist or specialist → specialist.</summary>
    Request,
    /// <summary>The reply to a <see cref="Request"/>.</summary>
    Response,
    /// <summary>Transfer of ownership: the receiver picks up the next step.</summary>
    Handoff,
    /// <summary>One-to-many notification (e.g. "run started").</summary>
    Broadcast,
    /// <summary>A clarifying question that blocks until answered.</summary>
    Question,
    /// <summary>The reply to a <see cref="Question"/>.</summary>
    Answer,
    /// <summary>Feedback / pushback from a reviewer agent.</summary>
    Critique
}

/// <summary>Adoption state for an agent that hasn't been built yet.</summary>
public enum ProposedAgentStatus
{
    /// <summary>Idea on the roadmap, no commitment yet.</summary>
    Proposed,
    /// <summary>Scheduled for a future phase.</summary>
    Planned,
    /// <summary>Under active development.</summary>
    InProgress
}
