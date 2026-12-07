namespace RuTeams.Application.Contracts.Assignments;

public sealed record UpdateAssignmentRequest(string Title, string Description, DateTime? DeadlineUtc, IReadOnlyList<Guid> FileIds);