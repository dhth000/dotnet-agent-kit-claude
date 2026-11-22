using System.Net;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;

namespace ReferenceApp.IntegrationTests.Api;

public sealed class PlatformTests(TestEnvironment environment) : IntegrationTest(environment)
{
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task HealthReady_AllDependenciesUp_Returns200(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = app.CreateClient();

        var status = HttpStatusCode.ServiceUnavailable;
        for (var attempt = 0; attempt < 40 && status != HttpStatusCode.OK; attempt++)
        {
            status = (await client.GetAsync("/health/ready", Ct)).StatusCode;
            if (status != HttpStatusCode.OK)
            {
                await Task.Delay(250, Ct);
            }
        }

        status.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/health/live", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApiDocument_V1_IsServed()
    {
        var app = await StartAsync(TestEnvironment.ProvidersUnderTest[0]);
        using var client = app.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("/api/v1/orders");
    }
}
