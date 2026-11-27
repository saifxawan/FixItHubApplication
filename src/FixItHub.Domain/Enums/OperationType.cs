namespace FixItHub.Domain.Enums;

/// <summary>Identifies the kind of offline operation stored in the sync queue.</summary>
public enum OperationType
{
    CreateRequest = 0,
    AddWorkUpdate = 1
}
