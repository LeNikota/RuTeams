using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Files;
using RuTeams.Domain.Entities;
using RuTeams.Infrastructure.Files;
using RuTeams.Infrastructure.Persistence;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Files;

public sealed class FilesEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_returns_metadata_and_persists_file()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await UploadAsync("notes.pdf", "application/pdf", "hello"u8.ToArray());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var file = await response.Content.ReadFromJsonAsync<FileDto>(Ct);
        file!.OriginalName.ShouldBe("notes.pdf");
        file.ContentType.ShouldBe("application/pdf");
        file.SizeBytes.ShouldBe(5);
        file.IsAttached.ShouldBeFalse();
        file.UploadedByUserId.ShouldNotBe(Guid.Empty);
        response.Headers.Location.ShouldNotBeNull();

        var stored = Directory.GetFiles(Factory.UploadRoot, "*.pdf", SearchOption.AllDirectories);
        stored.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Upload_blocked_extension_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await UploadAsync("malware.EXE", "application/octet-stream", [1, 2, 3]);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadErrorAsync(response)).Code.ShouldBe("FileTypeNotAllowed");
    }

    [Fact]
    public async Task Upload_too_large_returns_client_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var payload = new byte[FileRules.MaxFileSizeBytes + 1];
        var response = await UploadAsync("big.bin", "application/octet-stream", payload);

        ((int)response.StatusCode).ShouldBeOneOf(400, 413);
    }

    [Fact]
    public async Task Upload_requires_authentication()
    {
        await ResetAsync();

        var response = await UploadAsync("notes.txt", "text/plain", [1, 2, 3]);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Upload_without_file_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        using var form = new MultipartFormDataContent { { new StringContent("ignored"), "unrelated" } };
        var response = await Client.PostAsync("/api/files", form, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = await ReadErrorAsync(response);
        error.Code.ShouldBe("Validation");
        error.Errors.ShouldNotBeNull();
        error.Errors!.ShouldContainKey("file");
    }

    [Fact]
    public async Task Uploader_downloads_unattached_file_with_original_name()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var file = await UploadAndReadAsync("report.csv", "text/csv", "a,b,c"u8.ToArray());

        var response = await Client.GetAsync($"/api/files/{file.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
        response.Content.Headers.ContentDisposition!.FileName.ShouldBe("report.csv");
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("a,b,c");
    }

    [Fact]
    public async Task Other_user_cannot_download_or_see_unattached_file()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var file = await UploadAndReadAsync("private.txt", "text/plain", [1, 2]);

        AuthenticateAs(await RegisterAsync());

        var download = await Client.GetAsync($"/api/files/{file.Id}", Ct);
        download.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(download)).Code.ShouldBe("Forbidden");

        var metadata = await Client.GetAsync($"/api/files/{file.Id}/metadata", Ct);
        metadata.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_can_download_foreign_unattached_file()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var file = await UploadAndReadAsync("admin-view.txt", "text/plain", [1, 2]);

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "files-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var response = await adminClient.GetAsync($"/api/files/{file.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Unknown_file_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var download = await Client.GetAsync($"/api/files/{Guid.NewGuid()}", Ct);
        download.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(download)).Code.ShouldBe("FileNotFound");

        var metadata = await Client.GetAsync($"/api/files/{Guid.NewGuid()}/metadata", Ct);
        metadata.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Metadata_returns_uploader_file()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var file = await UploadAndReadAsync("meta.txt", "text/plain", [9, 9, 9]);

        var response = await Client.GetAsync($"/api/files/{file.Id}/metadata", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var metadata = await response.Content.ReadFromJsonAsync<FileDto>(Ct);
        metadata!.Id.ShouldBe(file.Id);
        metadata.SizeBytes.ShouldBe(3);
    }

    [Fact]
    public async Task ListMine_returns_only_own_files_paged_newest_first()
    {
        await ResetAsync();
        var uploader = await RegisterAsync();
        AuthenticateAs(uploader);
        var first = await UploadAndReadAsync("first.txt", "text/plain", [1]);
        var second = await UploadAndReadAsync("second.txt", "text/plain", [2]);

        var other = await RegisterAsync();
        var otherClient = ClientFor(other);
        await UploadAsync("other.txt", "text/plain", [3], otherClient);

        var page = await Client.GetFromJsonAsync<PagedResult<FileDto>>("/api/files/mine?page=1&pageSize=20", Ct);

        page!.TotalCount.ShouldBe(2);
        page.Items[0].Id.ShouldBe(second.Id);
        page.Items[1].Id.ShouldBe(first.Id);

        var firstPage = await Client.GetFromJsonAsync<PagedResult<FileDto>>("/api/files/mine?page=1&pageSize=1", Ct);
        firstPage!.TotalCount.ShouldBe(2);
        firstPage.Items.Count.ShouldBe(1);
        firstPage.TotalPages.ShouldBe(2);
    }

    [Fact]
    public async Task Empty_content_type_falls_back_to_octet_stream()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await UploadAsync("raw.dat", "", [1, 2, 3]);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<FileDto>(Ct))!.ContentType.ShouldBe("application/octet-stream");
    }

    [Fact]
    public async Task Orphan_cleanup_removes_only_files_past_retention()
    {
        await ResetAsync();
        var auth = await RegisterAsync();

        var stale = CreateOrphan(auth.User.Id, "stale.txt", DateTime.UtcNow.AddHours(-48));
        var recent = CreateOrphan(auth.User.Id, "recent.txt", DateTime.UtcNow.AddHours(-1));

        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StoredFiles.AddRange(stale, recent);
            await db.SaveChangesAsync(Ct);
        }

        var cleanup = Factory.Services.GetServices<IHostedService>().OfType<OrphanFileCleanupService>().Single();
        (await cleanup.RunOnceAsync(Ct)).ShouldBe(1);

        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = db.StoredFiles.Select(f => f.Id).ToList();
            ids.ShouldNotContain(stale.Id);
            ids.ShouldContain(recent.Id);
        }

        File.Exists(Path.Combine(Factory.UploadRoot, stale.RelativePath)).ShouldBeFalse();
        File.Exists(Path.Combine(Factory.UploadRoot, recent.RelativePath)).ShouldBeTrue();
    }

    private StoredFile CreateOrphan(Guid uploaderId, string fileName, DateTime createdAtUtc)
    {
        var relativePath = Path.Combine("2026", "01", fileName);
        var fullPath = Path.Combine(Factory.UploadRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, "orphan");

        return StoredFile.Create(fileName, fileName, relativePath, "text/plain", 6, uploaderId, createdAtUtc);
    }

    [Fact]
    public async Task Orphan_cleanup_removes_only_expired_unattached_files()
    {
        await ResetAsync();
        var auth = await RegisterAsync();
        var utcNow = DateTime.UtcNow;

        var stale = await CreateOrphanAsync(auth.User.Id, "stale.txt", utcNow.AddHours(-48));
        var fresh = await CreateOrphanAsync(auth.User.Id, "fresh.txt", utcNow.AddMinutes(-5));

        var cleanup = Factory.Services.GetServices<IHostedService>().OfType<OrphanFileCleanupService>().Single();
        var removed = await cleanup.RunOnceAsync(Ct);

        removed.ShouldBe(1);
        File.Exists(Path.Combine(Factory.UploadRoot, stale.RelativePath)).ShouldBeFalse();
        File.Exists(Path.Combine(Factory.UploadRoot, fresh.RelativePath)).ShouldBeTrue();

        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.StoredFiles.AnyAsync(f => f.Id == stale.Id, Ct)).ShouldBeFalse();
        (await db.StoredFiles.AnyAsync(f => f.Id == fresh.Id, Ct)).ShouldBeTrue();
    }

    private async Task<StoredFile> CreateOrphanAsync(Guid uploaderId, string fileName, DateTime createdAtUtc)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();

        var storageName = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        var relativePath = $"{createdAtUtc:yyyy}/{createdAtUtc:MM}/{storageName}";
        await storage.SaveAsync(new MemoryStream([1, 2, 3]), relativePath, Ct);

        var file = StoredFile.Create(fileName, storageName, relativePath, "text/plain", 3, uploaderId, createdAtUtc);
        db.StoredFiles.Add(file);
        await db.SaveChangesAsync(Ct);

        return file;
    }

    private async Task<HttpResponseMessage> UploadAsync(string fileName, string contentType, byte[] content, HttpClient? client = null)
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        if (!string.IsNullOrEmpty(contentType))
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);

        return await (client ?? Client).PostAsync("/api/files", form, Ct);
    }

    private async Task<FileDto> UploadAndReadAsync(string fileName, string contentType, byte[] content)
    {
        var response = await UploadAsync(fileName, contentType, content);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<FileDto>(Ct))!;
    }

    private async Task<ErrorResponse> ReadErrorAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct))!;

    private HttpClient ClientFor(AuthResponse auth)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }
}