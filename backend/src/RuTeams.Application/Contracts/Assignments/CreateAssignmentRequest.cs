namespace RuTeams.Application.Contracts.Assignments;

public sealed record CreateAssignmentRequest(string Title, string Description, DateTime? DeadlineUtc, IReadOnlyList<Guid> FileIds);