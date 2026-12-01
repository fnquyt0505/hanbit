using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

using Shouldly;

namespace Hanbit.Web.Tests;

/// <summary>/hangul/patchim — bảng phụ âm cuối (7 âm, nối âm, phụ âm cuối kép).</summary>
public class BatchimPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task BatchimPage_ShowsSevenSounds_LinkingAndDoubles()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/hangul/patchim");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();
        html.Split("data-sound=").Length.ShouldBe(8);
        html.ShouldContain("data-testid=\"batchim-linking\"");
        html.ShouldContain("data-testid=\"batchim-doubles\"");
        html.ShouldContain("[읻따]");
        html.Split("data-audio-button").Length.ShouldBeGreaterThan(25);
        html.ShouldContain("href=\"/hangul\" aria-current=\"page\"");
    }

    [Fact]
    public async Task HangulIndex_LinksToBatchimPage()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/hangul");

        html.ShouldContain("data-testid=\"batchim-card\"");
        html.ShouldContain("href=\"/hangul/patchim\"");
    }
}
