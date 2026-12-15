using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

using Shouldly;

namespace Hanbit.Web.Tests;

/// <summary>/tu-vung — ôn từ vựng theo chủ đề (T12.1).</summary>
public class VocabPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task VocabIndex_ListsAllTwentyTopicsInOrder_AndMarksNavCurrent()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/tu-vung");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();
        html.Split("data-topic=").Length.ShouldBe(21);
        html.IndexOf("data-topic=\"do-dung-hoc-tap\"", StringComparison.Ordinal)
            .ShouldBeLessThan(html.IndexOf("data-topic=\"mau-cau-thuong-gap\"", StringComparison.Ordinal));
        html.ShouldContain("학용품 · 소지품");
        html.ShouldContain("href=\"/tu-vung\" aria-current=\"page\"");
    }

    [Fact]
    public async Task TopicPage_ShowsWordsWithAudio_AndFiveGames()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/tu-vung/vi-tri-chi-dinh");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();
        html.Split("data-word=").Length.ShouldBe(16);
        html.Split("data-game=").Length.ShouldBe(6);
        html.ShouldContain("밑 / 아래");
        html.ShouldContain("Đứng trước danh từ.");
        html.ShouldContain("href=\"/tu-vung/vi-tri-chi-dinh/flashcard\"");
        html.Split("data-audio-button").Length.ShouldBe(16);
    }

    [Fact]
    public async Task FlashcardPage_EmbedsCardsJson()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/tu-vung/do-uong/flashcard");

        html.ShouldContain("id=\"flashcard-data\"");
        html.ShouldContain("\"ko\":\"물\"");
        html.ShouldContain("\"vi\":\"Nước ép\"");
        html.ShouldContain("vocab-flashcard.js");
    }

    [Theory]
    [InlineData("/tu-vung/khong-co")]
    [InlineData("/tu-vung/khong-co/flashcard")]
    [InlineData("/tu-vung/..%2Fcourses")]
    public async Task UnknownTopic_Returns404(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("flashcard")]
    [InlineData("ghep-cap")]
    [InlineData("xep-chu")]
    [InlineData("viet")]
    [InlineData("phat-am")]
    public async Task GamePages_Render_AndTopicLinksToEach(string game)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/tu-vung/mon-an/{game}");
        var topicHtml = await client.GetStringAsync("/tu-vung/mon-an");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        topicHtml.ShouldContain($"href=\"/tu-vung/mon-an/{game}\"");
        topicHtml.ShouldNotContain("Sắp có");
    }

    [Theory]
    [InlineData("/tu-vung/khong-co/ghep-cap")]
    [InlineData("/tu-vung/khong-co/xep-chu")]
    [InlineData("/tu-vung/khong-co/viet")]
    [InlineData("/tu-vung/khong-co/phat-am")]
    public async Task GamePages_UnknownTopic_Return404(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
