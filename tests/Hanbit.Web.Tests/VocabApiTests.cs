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

    [Fact]
    public async Task Write_ReturnsQuestionsWithIdAndMeaningOnly()
    {
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync("/api/vocab/tinh-tu/write?seed=3");

        using var document = JsonDocument.Parse(json);
        var questions = document.RootElement.GetProperty("questions");
        questions.GetArrayLength().ShouldBe(10);
        foreach (var question in questions.EnumerateArray())
        {
            question.EnumerateObject().Select(p => p.Name).ShouldBe(["id", "vi"]);
        }
    }

    [Fact]
    public async Task Hint_ReturnsFirstSyllableAndCount()
    {
        using var client = factory.CreateClient();

        var hint = await client.GetFromJsonAsync<Hanbit.Domain.Vocab.WriteHint>("/api/vocab/do-dung-hoc-tap/hint/t01-22", TestJson.Options);

        hint.ShouldBe(new Hanbit.Domain.Vocab.WriteHint("우", 2));
    }

    [Theory]
    [InlineData("/api/vocab/khong-co/write")]
    [InlineData("/api/vocab/khong-co/hint/t01-22")]
    [InlineData("/api/vocab/do-dung-hoc-tap/hint/t02-01")]
    public async Task Write_UnknownTopicOrWord_Returns404(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Check_WriteWrong_ReturnsExpectedAndDifferences()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check", new VocabCheckRequest("do-dung-hoc-tap", "t01-22", "write", "우선"));

        var body = await response.Content.ReadFromJsonAsync<VocabCheckResponse>(TestJson.Options);
        body.ShouldNotBeNull();
        body.Correct.ShouldBeFalse();
        body.Expected.ShouldBe("우산");
        body.Hints.ShouldBe(["Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)"]);
    }

    [Theory]
    [InlineData("vi-tri-chi-dinh", "t08-04", "아래")]
    [InlineData("mau-cau-thuong-gap", "t20-12", "얼마 예요")]
    public async Task Check_WriteCorrect_HasNoDifferences(string topic, string wordId, string answer)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check", new VocabCheckRequest(topic, wordId, "write", answer));

        var json = await response.Content.ReadAsStringAsync();
        json.ShouldStartWith("{\"correct\":true");
        json.ShouldNotContain("hints");
    }

    [Fact]
    public async Task Check_WriteEmptyAnswer_IsWrongNotBadRequest()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/check", new VocabCheckRequest("do-uong", "t06-01", "write", ""));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VocabCheckResponse>(TestJson.Options);
        body.ShouldNotBeNull();
        body.Correct.ShouldBeFalse();
        body.Expected.ShouldBe("물");
        body.Hints.ShouldBe([]);
    }

    // ── Kết quả lượt chơi (T12.5) ──

    private async Task<HttpResponseMessage> PostResultAsync(object body)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/vocab/result", body);
    }

    [Fact]
    public async Task Result_Match_ReturnsStarsAndRecord()
    {
        using var response = await PostResultAsync(new { topic = "mon-an", game = "match", correct = 10, total = 10, mistakes = 1, timeMs = 31_200 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VocabResultResponse>(TestJson.Options);
        body.ShouldNotBeNull();
        body.Key.ShouldBe("mon-an/match");
        body.Stars.ShouldBe(2);
        body.NewBestStars.ShouldBeTrue();
        body.NewBestTime.ShouldBeTrue();
        body.Record.Stars.ShouldBe(2);
        body.Record.BestTimeMs.ShouldBe(31_200);
        body.Record.Plays.ShouldBe(1);
    }

    [Fact]
    public async Task Result_WithPreviousRecord_KeepsBest()
    {
        using var response = await PostResultAsync(new
        {
            topic = "mon-an",
            game = "write",
            correct = 3,
            total = 10,
            hinted = 2,
            previous = new { stars = 3, bestTimeMs = (int?)null, plays = 4, lastPlayedAt = "2026-12-01T00:00:00Z" },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VocabResultResponse>(TestJson.Options);
        body!.Key.ShouldBe("mon-an/write");
        body.Stars.ShouldBe(1);
        body.NewBestStars.ShouldBeFalse();
        body.Record.Stars.ShouldBe(3);
        body.Record.Plays.ShouldBe(5);
        (await response.Content.ReadAsStringAsync()).ShouldContain("\"bestTimeMs\":null");
    }

    [Fact]
    public async Task Result_FlashcardFullRound_Accepted()
    {
        using var response = await PostResultAsync(new { topic = "mon-an", game = "flashcard", correct = 14, total = 15 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<VocabResultResponse>(TestJson.Options))!.Stars.ShouldBe(3);
    }

    public static TheoryData<string> InvalidResults => new()
    {
        """{ "topic": "khong-co", "game": "build", "correct": 1, "total": 1 }""",
        """{ "topic": "mon-an", "game": "ghep-cap", "correct": 1, "total": 1 }""",
        """{ "topic": "mon-an", "game": "build", "correct": 1, "total": 0 }""",
        """{ "topic": "mon-an", "game": "build", "correct": 1, "total": 16 }""",
        """{ "topic": "mon-an", "game": "build", "correct": 6, "total": 5 }""",
        """{ "topic": "mon-an", "game": "write", "correct": 4, "total": 5, "hinted": 2 }""",
        """{ "topic": "mon-an", "game": "flashcard", "correct": 3, "total": 5 }""",
        """{ "topic": "mon-an", "game": "match", "correct": 10, "total": 10 }""",
        """{ "topic": "mon-an", "game": "match", "correct": 10, "total": 10, "timeMs": 0 }""",
        """{ "topic": "mon-an", "game": "match", "correct": 10, "total": 10, "timeMs": 1000, "mistakes": -1 }""",
    };

    [Theory]
    [MemberData(nameof(InvalidResults))]
    public async Task Result_Invalid_Returns400(string json)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/vocab/result", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ── Phát âm (T12.6) ──

    [Fact]
    public async Task Speak_ReturnsWordsToRead()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/vocab/vi-tri-chi-dinh/speak?seed=2");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SpeakResponse>(TestJson.Options);
        body!.Questions.Count.ShouldBe(10);
        body.Questions.ShouldAllBe(q => q.Ko.Length > 0 && q.Vi.Length > 0 && q.Romanization.Length > 0);
        body.Questions.ShouldNotContain(q => q.Ko.Contains('/')); // chỉ dạng chuẩn để đọc
        (await client.GetAsync("/api/vocab/khong-co/speak")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("우유", 100, true)]
    [InlineData("우요", 50, false)] // ㅇ đầu câm → chỉ so ㅜ ㅠ, sai 1/2
    [InlineData("오이", 0, false)]
    [InlineData("1", 0, false)]
    public async Task Pronounce_ScoresHeardText(string heard, int percent, bool passed)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/vocab/pronounce", new PronounceRequest("do-uong", "t06-04", [heard]));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Hanbit.Domain.Vocab.SpeakAssessment>(TestJson.Options);
        body!.Percent.ShouldBe(percent);
        body.Passed.ShouldBe(passed);
        body.Heard.ShouldBe(heard);
        body.Verdict.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Pronounce_Invalid_Returns400()
    {
        using var client = factory.CreateClient();

        (await client.PostAsJsonAsync("/api/vocab/pronounce", new PronounceRequest("do-uong", "khong-co", ["우유"]))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/vocab/pronounce", new PronounceRequest("do-uong", "t06-04", null))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/vocab/pronounce", new PronounceRequest("do-uong", "t06-04", ["a", "b", "c", "d", "e", "f"]))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/vocab/pronounce", new PronounceRequest("do-uong", "t06-04", [new string('가', 201)]))).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Result_SpeakGame_Accepted()
    {
        using var response = await PostResultAsync(new { topic = "mon-an", game = "speak", correct = 8, total = 10, hinted = 2 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VocabResultResponse>(TestJson.Options);
        body!.Key.ShouldBe("mon-an/speak");
        body.Stars.ShouldBe(3); // 8 + ½ × 2 = 9/10
    }
}
