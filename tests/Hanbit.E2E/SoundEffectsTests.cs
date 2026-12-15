using System.Text.RegularExpressions;

using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>T12.8: âm thanh trò chơi ôn từ — đúng "ting", sai, xong lượt; nút loa tắt được và nhớ lựa chọn.</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class SoundEffectsTests(WebServerFixture server)
{
    private const string RecordSounds = "window.__sfx = []; window.addEventListener('hanbit:sfx', (e) => window.__sfx.push(e.detail));";

    private static readonly Dictionary<string, string> Drinks = new(StringComparer.Ordinal)
    {
        ["물"] = "Nước",
        ["주스"] = "Nước ép",
        ["커피"] = "Cà phê",
        ["우유"] = "Sữa",
    };

    private static Regex Exact(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    private static Task<string[]> SoundsAsync(IPage page) => page.EvaluateAsync<string[]>("() => window.__sfx");

    private static async Task PlayMatchAsync(IPage page, bool oneWrong)
    {
        await page.GetByTestId("match-start").ClickAsync();
        var words = page.GetByTestId("match-word");
        var meanings = page.GetByTestId("match-meaning");
        await Assertions.Expect(words).ToHaveCountAsync(4);
        if (oneWrong)
        {
            await words.Filter(new() { HasTextString = "물" }).ClickAsync();
            await meanings.Filter(new() { HasTextRegex = Exact("Sữa") }).ClickAsync();
            await Assertions.Expect(page.GetByTestId("match-mistakes")).ToHaveTextAsync("1");
        }

        foreach (var (ko, vi) in Drinks)
        {
            await words.Filter(new() { HasTextRegex = Exact(ko) }).ClickAsync();
            await meanings.Filter(new() { HasTextRegex = Exact(vi) }).ClickAsync();
            await Assertions.Expect(words.Filter(new() { HasTextRegex = Exact(ko) })).ToBeDisabledAsync();
        }

        await Assertions.Expect(page.GetByTestId("match-done")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Match_PlaysCorrectWrongAndComplete_MuteIsRemembered()
    {
        var page = await server.NewPageAsync();
        await page.AddInitScriptAsync(RecordSounds);
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong/ghep-cap");
        await Assertions.Expect(page.GetByTestId("sound-toggle")).ToHaveAttributeAsync("aria-pressed", "true");

        await PlayMatchAsync(page, oneWrong: true);
        await page.WaitForFunctionAsync("() => window.__sfx.includes('complete')");
        (await SoundsAsync(page)).ShouldBe(["wrong", "correct", "correct", "correct", "correct", "complete"]);

        // Tắt loa → tải lại trang vẫn tắt, chơi không phát âm nào
        await page.GetByTestId("sound-toggle").ClickAsync();
        await Assertions.Expect(page.GetByTestId("sound-toggle")).ToHaveAttributeAsync("aria-pressed", "false");
        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId("sound-toggle")).ToHaveAttributeAsync("aria-pressed", "false");
        (await page.EvaluateAsync<string>("() => localStorage.getItem('hanbit.settings.v1')")).ShouldContain("\"sound\":false");

        await PlayMatchAsync(page, oneWrong: true);
        await page.WaitForTimeoutAsync(600);
        (await SoundsAsync(page)).ShouldBeEmpty();

        // Bật lại → nghe thử một tiếng "ting"
        await page.GetByTestId("sound-toggle").ClickAsync();
        await page.WaitForFunctionAsync("() => window.__sfx.length === 1");
        (await SoundsAsync(page)).ShouldBe(["correct"]);
    }

    [Fact]
    public async Task Flashcard_RememberedCard_Ting()
    {
        var page = await server.NewPageAsync();
        await page.AddInitScriptAsync(RecordSounds);
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong/flashcard");

        await page.GetByTestId("flashcard-flip").ClickAsync();
        await page.GetByTestId("flashcard-again").ClickAsync();
        (await SoundsAsync(page)).ShouldBeEmpty(); // "Chưa nhớ" không phát âm
        await page.GetByTestId("flashcard-flip").ClickAsync();
        await page.GetByTestId("flashcard-known").ClickAsync();

        (await SoundsAsync(page)).ShouldBe(["correct"]);
    }
}
