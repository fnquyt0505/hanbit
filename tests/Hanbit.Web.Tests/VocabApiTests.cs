using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hanbit.Web.Controllers.Api;

using Microsoft.AspNetCore.Mvc.Testing;

using Shouldly;

namespace Hanbit.Web.Tests;

/// <summary>/api/vocab — trò chơi ôn từ theo chủ đề (giai đoạn 12).</summary>
public class VocabApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Match_ReturnsBoards_WithoutMeaningOnWords()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/vocab/mon-an/match?seed=5");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var boards = document.RootElement.GetProperty("boards");
        boards.GetArrayLength().ShouldBe(2);
        document.RootElement.GetProperty("penaltySeconds").GetInt32().ShouldBe(3);
        foreach (var board in boards.EnumerateArray())
        {
            board.GetProperty("words").GetArrayLength().ShouldBe(5);
            board.GetProperty("meanings").GetArrayLength().ShouldBe(5);
            foreach (var word in board.GetProperty("words").EnumerateArray())
            {
                word.EnumerateObject().Select(p => p.Name).ShouldBe(["id", "ko", "speak"]);
            }
        }
    }

    [Fact]
    public async Task Match_SameSeed_SameBoards()
    {
        using var client = factory.CreateClient();

        var first = await client.GetStringAsync("/api/vocab/dia-diem/match?seed=11");
        var second = await client.GetStringAsync("/api/vocab/dia-diem/match?seed=11");

        second.ShouldBe(first);
    }

    [Fact]
    public async Task Match_UnknownTopic_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/vocab/khong-co/match");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("t01-22", "Cái ô, dù", true)]
    [InlineData("t01-22", "Cái ví", false)]
    public async Task Check_Meaning_ReturnsCorrectOnly(string wordId, string answer, bool expected)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check",
            new VocabCheckRequest("do-dung-hoc-tap", wordId, "meaning", answer));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldBe($"{{\"correct\":{expected.ToString().ToLowerInvariant()}}}");
    }

    [Theory]
    [InlineData("do-dung-hoc-tap", "t99-99", "meaning", "x")]
    [InlineData("khong-co", "t01-22", "meaning", "x")]
    [InlineData("do-dung-hoc-tap", "t02-01", "meaning", "Phòng")] // từ của chủ đề khác
    [InlineData("do-dung-hoc-tap", "t01-22", "dap-an", "x")]
    [InlineData("do-dung-hoc-tap", "t01-22", "meaning", null)]
    public async Task Check_InvalidRequest_Returns400(string topic, string wordId, string kind, string? answer)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check", new VocabCheckRequest(topic, wordId, kind, answer));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Check_TooLongAnswer_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check",
            new VocabCheckRequest("do-dung-hoc-tap", "t01-22", "meaning", new string('a', VocabCheckRequest.MaxAnswerLength + 1)));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
