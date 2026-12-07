namespace RuTeams.Application.Files;

public sealed record FileDownload(Stream Content, string ContentType, string FileName);