using System.Text.RegularExpressions;

using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>Trò 2 — Ghép cặp tính giờ (T12.2).</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class VocabMatchTests(WebServerFixture server)
{
    /// <summary>Chủ đề "Đồ uống" (content/topics/do-uong.json) — 4 từ → 1 màn.</summary>
    private static readonly Dictionary<string, string> Drinks = new(StringComparer.Ordinal)
    {
        ["물"] = "Nước",
        ["주스"] = "Nước ép",
        ["커피"] = "Cà phê",
        ["우유"] = "Sữa",
    };

    /// <summary>Khớp nguyên văn (cho phép khoảng trắng hai đầu) — "Nước" không khớp "Nước ép".</summary>
    private static Regex Exact(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    [Fact]
    public async Task Match_OneWrongThenAllCorrect_FinishesWithPenalty()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 390, Height = 844 });
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        await page.Locator("[data-game=ghep-cap]").GetByRole(AriaRole.Link, new() { Name = "Chơi" }).ClickAsync();
        await page.GetByTestId("match-start").ClickAsync();

        var words = page.GetByTestId("match-word");
        var meanings = page.GetByTestId("match-meaning");
        await Assertions.Expect(words).ToHaveCountAsync(4);

        // Sai 1 lần: 물 ↔ Sữa
        await words.Filter(new() { HasTextString = "물" }).ClickAsync();
        await meanings.Filter(new() { HasTextRegex = Exact("Sữa") }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("match-mistakes")).ToHaveTextAsync("1");
        await Assertions.Expect(words.Filter(new() { HasTextString = "물" })).ToBeEnabledAsync();

        foreach (var (ko, vi) in Drinks)
        {
            await meanings.Filter(new() { HasTextRegex = Exact(vi) }).ClickAsync(); // chọn nghĩa trước cũng được
            await words.Filter(new() { HasTextRegex = Exact(ko) }).ClickAsync();
            await Assertions.Expect(words.Filter(new() { HasTextRegex = Exact(ko) })).ToBeDisabledAsync();
        }

        var done = page.GetByTestId("match-done");
        await Assertions.Expect(done).ToBeVisibleAsync();
        await Assertions.Expect(done).ToContainTextAsync("Sai 1 lần (+3 giây)");
        await Assertions.Expect(page.GetByTestId("match-total")).ToContainTextAsync("giây");

        // T12.5: sai 1 lần → 2 sao, lượt đầu → kỷ lục mới, lưu vào localStorage
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveTextAsync("★★☆");
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveAttributeAsync("aria-label", "2 trên 3 sao");
        await Assertions.Expect(page.GetByTestId("game-time-best")).ToBeVisibleAsync();
        var record = await page.EvaluateAsync<int>("() => JSON.parse(localStorage.getItem('hanbit.progress.v1')).games['do-uong/match'].stars");
        record.ShouldBe(2);

        await page.GetByTestId("match-again").ClickAsync();
        await Assertions.Expect(words).ToHaveCountAsync(4);
        await Assertions.Expect(page.GetByTestId("match-mistakes")).ToHaveTextAsync("0");

        // Trang chủ đề: thẻ trò ghép cặp hiện sao + kỷ lục; trang danh sách: tổng sao của chủ đề
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        var card = page.Locator("[data-game=ghep-cap]").GetByTestId("game-record");
        await Assertions.Expect(card.GetByRole(AriaRole.Img)).ToHaveAttributeAsync("aria-label", "Tốt nhất 2 trên 3 sao");
        await Assertions.Expect(card).ToContainTextAsync("1 lượt");
        await Assertions.Expect(card.GetByTestId("game-best-time")).ToContainTextAsync("Kỷ lục");
        await Assertions.Expect(page.Locator("[data-game=viet]").GetByTestId("game-record").GetByRole(AriaRole.Img))
            .ToHaveAttributeAsync("aria-label", "Chưa chơi");

        await page.GotoAsync($"{server.BaseUrl}/tu-vung");
        await Assertions.Expect(page.Locator("[data-topic=do-uong]").GetByTestId("topic-stars")).ToContainTextAsync("2/15");
        await Assertions.Expect(page.Locator("[data-topic=mon-an]").GetByTestId("topic-stars")).ToBeHiddenAsync();
    }
}
