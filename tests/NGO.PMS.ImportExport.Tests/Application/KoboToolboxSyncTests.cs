using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NGO.PMS.Contracts.Services;
using NGO.PMS.ImportExport.Application.Abstractions;
using NGO.PMS.ImportExport.Domain.Entities;
using NGO.PMS.ImportExport.Domain.Enums;
using NGO.PMS.ImportExport.Infrastructure.Services;
using NGO.PMS.ImportExport.Tests.Helpers;
using NSubstitute;

namespace NGO.PMS.ImportExport.Tests.Application;

public class KoboToolboxSyncTests
{
    [Fact]
    public async Task Client_TestConnection_Should_Normalize_Url_Send_Token_And_Extract_Fields()
    {
        HttpRequestMessage? captured = null;
        var json = """
        {
          "name": "Adama Beneficiary Survey",
          "deployment__submission_count": 42,
          "content": {
            "survey": [
              { "type": "begin_group", "name": "group_demo" },
              { "type": "text", "name": "first_name", "$xpath": "group_demo/first_name", "label": ["First Name"] },
              { "type": "select_one", "name": "gender", "$xpath": "group_demo/gender", "label": "Gender" },
              { "type": "end_group", "name": "group_demo" }
            ]
          }
        }
        """;

        var http = CreateMockHttpClient(_ =>
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }, req => captured = req);

        var client = new KoboToolboxClient(http, NullLogger<KoboToolboxClient>.Instance);
        var result = await client.TestConnectionAsync(
            "https://kf.kobotoolbox.org/api/v2/assets/aBcD1234/",
            "Token secret-kobo-token",
            formId: null);

        result.Connected.Should().BeTrue();
        result.ResolvedFormId.Should().Be("aBcD1234");
        result.AssetName.Should().Be("Adama Beneficiary Survey");
        result.SubmissionCount.Should().Be(42);
        result.Fields.Should().HaveCount(2);
        result.Fields[0].Name.Should().Be("group_demo/first_name");
        result.Fields[0].Label.Should().Be("First Name");

        captured.Should().NotBeNull();
        captured!.RequestUri!.ToString().Should().Be("https://kf.kobotoolbox.org/api/v2/assets/aBcD1234/?format=json");
        captured.Headers.Authorization!.Scheme.Should().Be("Token");
        captured.Headers.Authorization.Parameter.Should().Be("secret-kobo-token");
    }

    [Fact]
    public async Task Client_FetchSubmissions_Should_Filter_Incrementally_And_Flatten_Groups()
    {
        HttpRequestMessage? captured = null;
        var json = """
        {
          "count": 1,
          "results": [
            {
              "_id": 105,
              "_submission_time": "2026-12-18T10:15:00+00:00",
              "group_demo": { "first_name": "Fatuma", "last_name": "Hussien" },
              "phone": "+251911000111"
            }
          ]
        }
        """;

        var http = CreateMockHttpClient(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        }, req => captured = req);

        var client = new KoboToolboxClient(http, NullLogger<KoboToolboxClient>.Instance);
        var fetch = await client.FetchSubmissionsAsync("https://kf.kobotoolbox.org", "my-token", "form123", afterSubmissionId: 100);

        fetch.Success.Should().BeTrue();
        fetch.Submissions.Should().ContainSingle();
        fetch.Submissions[0].NumericId.Should().Be(105);
        fetch.Submissions[0].ExternalId.Should().Be("105");
        fetch.Submissions[0].Fields["group_demo/first_name"].Should().Be("Fatuma");
        Uri.UnescapeDataString(captured!.RequestUri!.Query).Should().Contain("\"_id\":{\"$gt\":100}");
    }

    [Fact]
    public void MappingHelper_Should_Resolve_Suffix_And_Defaults()
    {
        var raw = new Dictionary<string, string?>
        {
            ["group_demo/first_name"] = "Almaz",
            ["group_demo/last_name"] = "Tadesse",
            ["gender"] = "Female"
        };

        var mapping = """
        {
          "fields": {
            "first_name": "firstName",
            "group_demo/last_name": "lastName",
            "gender": "gender"
          },
          "defaults": {
            "cohortName": "Adama Cohort 1"
          }
        }
        """;

        var mapped = KoboMappingHelper.MapSubmission(mapping, raw);
        mapped["firstName"].Should().Be("Almaz");
        mapped["lastName"].Should().Be("Tadesse");
        mapped["gender"].Should().Be("Female");
        mapped["cohortName"].Should().Be("Adama Cohort 1");
    }

    [Fact]
    public async Task Executor_Should_Sync_Ingest_And_Advance_Watermark()
    {
        var orgId = Guid.NewGuid();
        using var db = ImportExportTestFixture.CreateInMemoryDbContext(orgId);

        var config = DataSyncConfig.Create(
            orgId,
            "Kobo Participants",
            DataSourceType.KoboToolbox,
            "https://kf.kobotoolbox.org",
            "tok-123",
            "asset-uid-1",
            "Participants",
            "Participant",
            """{"first_name":"firstName","last_name":"lastName"}""",
            "*/15 * * * *");
        db.DataSyncConfigs.Add(config);
        await db.SaveChangesAsync();

        var koboClient = Substitute.For<IKoboToolboxClient>();
        koboClient.FetchSubmissionsAsync("https://kf.kobotoolbox.org", "tok-123", "asset-uid-1", null, 200, Arg.Any<CancellationToken>())
            .Returns(new NGO.PMS.ImportExport.Application.Abstractions.KoboFetchResult(
                true,
                null,
                [
                    new(201, "201", DateTimeOffset.UtcNow, new() { ["first_name"] = "Chaltu", ["last_name"] = "Bekele" }),
                    new(202, "202", DateTimeOffset.UtcNow, new() { ["first_name"] = "Fatuma", ["last_name"] = "Hussien" })
                ]));

        var ingestor = Substitute.For<IKoboRecordIngestor>();
        ingestor.TargetModule.Returns("Participants");
        ingestor.IngestAsync(Arg.Is<KoboIngestRequest>(r => r.ExternalSubmissionId == "201"), Arg.Any<CancellationToken>())
            .Returns(new KoboIngestItemResult(true, false, Guid.NewGuid().ToString()));
        ingestor.IngestAsync(Arg.Is<KoboIngestRequest>(r => r.ExternalSubmissionId == "202"), Arg.Any<CancellationToken>())
            .Returns(new KoboIngestItemResult(false, true, null, "Duplicate"));

        var executor = new DataSyncExecutor(db, koboClient, [ingestor], NullLogger<DataSyncExecutor>.Instance);
        var result = await executor.ExecuteSyncAsync(config.Id);

        result.Status.Should().Be("Success");
        result.FetchedCount.Should().Be(2);
        result.CreatedCount.Should().Be(1);
        result.SkippedDuplicateCount.Should().Be(1);
        result.FailedCount.Should().Be(0);
        result.HighestSubmissionId.Should().Be(202);

        config.LastSyncedSubmissionId.Should().Be(202);
        config.LastSyncStatus.Should().Be("Success");
    }

    [Fact]
    public async Task Executor_Webhook_Should_Verify_Secret_And_Ingest()
    {
        var orgId = Guid.NewGuid();
        using var db = ImportExportTestFixture.CreateInMemoryDbContext(orgId);

        var config = DataSyncConfig.Create(
            orgId,
            "Kobo Webhook Feedback",
            DataSourceType.KoboToolbox,
            "https://kf.kobotoolbox.org",
            "webhook-secret-99",
            "asset-fb-1",
            "Feedback",
            "FeedbackItem",
            """{"complaint":"description","location":"location"}""",
            null);
        db.DataSyncConfigs.Add(config);
        await db.SaveChangesAsync();

        var ingestor = Substitute.For<IKoboRecordIngestor>();
        ingestor.TargetModule.Returns("Feedback");
        ingestor.IngestAsync(Arg.Any<KoboIngestRequest>(), Arg.Any<CancellationToken>())
            .Returns(new KoboIngestItemResult(true, false, Guid.NewGuid().ToString()));

        var executor = new DataSyncExecutor(db, Substitute.For<IKoboToolboxClient>(), [ingestor], NullLogger<DataSyncExecutor>.Instance);

        var payload = """{"_id":9001,"_submission_time":"2026-12-18T12:00:00Z","complaint":"Kit pedal missing","location":"Adama"}""";

        await FluentActions.Invoking(() => executor.ProcessWebhookAsync(config.Id, payload, "wrong-secret"))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        var ok = await executor.ProcessWebhookAsync(config.Id, payload, "webhook-secret-99");
        ok.Status.Should().Be("Success");
        ok.CreatedCount.Should().Be(1);
        ok.HighestSubmissionId.Should().Be(9001);
    }

    private static HttpClient CreateMockHttpClient(
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        Action<HttpRequestMessage>? onRequest = null)
    {
        return new HttpClient(new StubHandler(req =>
        {
            onRequest?.Invoke(req);
            return responder(req);
        }));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(fn(request));
    }
}
