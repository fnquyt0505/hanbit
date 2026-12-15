using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

using Shouldly;

namespace Hanbit.Web.Tests;

/// <summary>
/// "Bài học" và "Ôn tập" tạm ẩn (chốt 2026-12-15): <c>Features:Lessons/Review = false</c> (production) → trang "Sắp ra mắt",
/// API 404, menu không bấm được, không có liên kết/sitemap tới hai phần này. Môi trường test (Development) mặc định bật.
/// </summary>
public class ComingSoonTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient Client() => factory
        .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Features:Lessons"] = "false", ["Features:Review"] = "false" })))
        .CreateClient();

    [Fact]
    public void ProductionConfig_KeepsLessonsAndReviewHidden()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
        var features = document.RootElement.GetProperty("Features");

        features.GetProperty("Lessons").GetBoolean().ShouldBeFalse();
        features.GetProperty("Review").GetBoolean().ShouldBeFalse();
    }

    [Theory]
    [InlineData("/learn", "lessons", "Bài học")]
    [InlineData("/learn/beginner", "lessons", "Bài học")]
    [InlineData("/learn/beginner/chao-hoi", "lessons", "Bài học")]
    [InlineData("/learn/snu-1a/cai-nay-la-gi", "lessons", "Bài học")]
    [InlineData("/review", "review", "Ôn tập")]
    public async Task Pages_ShowComingSoon(string path, string feature, string name)
    {
        using var client = Client();

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();
        html.ShouldContain($"data-feature=\"{feature}\"");
        html.ShouldContain($"<title>{name} — Sắp ra mắt");
        html.ShouldContain("<meta name=\"robots\" content=\"noindex\" />");
        html.ShouldNotContain("lesson-data");
        html.ShouldNotContain("review-session.js");
    }

    [Fact]
    public async Task Apis_Return404()
    {
        using var client = Client();

        (await client.GetAsync("/api/lessons/beginner/chao-hoi")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.PostAsJsonAsync("/api/lessons/beginner/chao-hoi/complete", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.PostAsJsonAsync("/api/exercises/check", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.PostAsJsonAsync("/api/reviews/due", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.PostAsJsonAsync("/api/reviews/grade", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/dashboard")]
    [InlineData("/profile")]
    [InlineData("/tu-vung")]
    public async Task OtherPages_HaveNoLinksToHiddenFeatures_NavShowsComingSoon(string path)
    {
        using var client = Client();

        var html = await client.GetStringAsync(path);

        html.ShouldNotContain("href=\"/learn");
        html.ShouldNotContain("href=\"/review");
        html.Split("data-coming-soon").Length.ShouldBeGreaterThanOrEqualTo(5); // 2 mục × (sidebar + thanh dưới)
        html.ShouldContain("Sắp ra mắt");
        html.ShouldContain("href=\"/tu-vung\"");
    }

    [Fact]
    public async Task Sitemap_ExcludesLessons()
    {
        using var client = Client();

        var xml = await client.GetStringAsync("/sitemap.xml");

        xml.ShouldNotContain("/learn");
        xml.ShouldContain("/tu-vung");
        xml.ShouldContain("/hangul/patchim");
    }

    [Fact]
    public async Task OtherFeatures_StillWork()
    {
        using var client = Client();

        (await client.GetAsync("/hangul")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/tu-vung/mon-an/phat-am")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/api/vocab/mon-an/match")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
