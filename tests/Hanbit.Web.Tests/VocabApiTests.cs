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

    [Fact]
    public async Task Build_ReturnsPuzzlesWithBlocksAndSlots()
    {
        using var client = factory.CreateClient();

        var body = await client.GetFromJsonAsync<BuildResponse>("/api/vocab/do-uong/build?seed=1", TestJson.Options);

        body.ShouldNotBeNull();
        body.Puzzles.Count.ShouldBe(4);
        var water = body.Puzzles.Single(p => p.Id == "t06-01");
        water.Mode.ShouldBe("jamo");
        water.Vi.ShouldBe("Nước");
        water.Blocks.ShouldContain("ㅁ");
        water.SlotGroups.ShouldBe([3]);
        body.Puzzles.Single(p => p.Id == "t06-02").Mode.ShouldBe("syllable");
    }

    [Fact]
    public async Task Build_UnknownTopic_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/vocab/khong-co/build");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("do-uong", "t06-01", "ㅁㅜㄹ", true, "물", "mul", null)]
    [InlineData("dong-tu-khac", "t16-25", "걸다", false, "걷다", "geotda", "Chia: 걸어요.")]
    [InlineData("vi-tri-chi-dinh", "t08-04", "ㅁㅣㅌ", true, "밑 / 아래", "mit", null)]
    public async Task Check_Build_RevealsExpectedAnswer(string topic, string wordId, string answer, bool correct, string expected, string romanization, string? note)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check", new VocabCheckRequest(topic, wordId, "build", answer));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VocabCheckResponse>(TestJson.Options);
        body.ShouldBe(new VocabCheckResponse(correct, expected, romanization, note));
    }
}
