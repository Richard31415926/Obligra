namespace Obligra.Api.Domain.Enums;

// Describe how two obligations relate in the execution graph.
public enum DependencyType
{
    FinishToStart = 1,
    FinishToFinish = 2,
    StartToStart = 3
}
