namespace RuTeams.Application.Contracts.Submissions;

public sealed record SubmitAssignmentRequest(string Comment, IReadOnlyList<Guid> FileIds);