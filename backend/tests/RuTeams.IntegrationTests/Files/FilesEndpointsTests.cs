using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Files;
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