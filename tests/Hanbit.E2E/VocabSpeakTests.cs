using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>
/// Trò 5 — Phát âm (T12.6). Nhận dạng giọng nói được giả lập: mỗi lần bấm micro lấy một danh sách câu "nghe được"
/// từ <c>window.__heard</c> (rỗng = không nghe thấy gì).
/// </summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class VocabSpeakTests(WebServerFixture server)
{
    private const string FakeRecognition = """
        window.__heard = [];
        class FakeRecognition {
          start() {
            setTimeout(() => {
              const next = window.__heard.shift() ?? [];
              if (next.length) this.onresult?.({ results: [next.map((transcript) => ({ transcript }))] });
              this.onend?.();
            }, 30);
          }
          stop() {}
        }
        Object.defineProperty(window, 'SpeechRecognition', { value: FakeRecognition, configurable: true });
        Object.defineProperty(window, 'webkitSpeechRecognition', { value: FakeRecognition, configurable: true });
        """;

    /// <summary>Chờ lần nghe/chấm trước xong (bấm lúc đang nghe = dừng nghe) rồi "nói" một câu.</summary>
    private static async Task SayAsync(IPage page, string? heard)
    {
        var record = page.GetByTestId("speak-record");
        await Assertions.Expect(record).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(record).ToBeEnabledAsync();
        await page.EvaluateAsync("t => window.__heard.push(t === null ? [] : [t])", heard);
        await record.ClickAsync();
        await Assertions.Expect(record).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(record).ToBeEnabledAsync();
    }

    [Fact]
    public async Task Speak_LowScoreMustRetry_SkipAfterThree_ThenStars()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 390, Height = 844 });
        await page.AddInitScriptAsync(FakeRecognition);
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        await page.Locator("[data-game=phat-am]").GetByRole(AriaRole.Link, new() { Name = "Chơi" }).ClickAsync();

        var word = page.GetByTestId("speak-word");
        var result = page.GetByTestId("speak-result");
        await Assertions.Expect(word).Not.ToBeEmptyAsync();

        // Từ 1: nghe sai → dưới 70%, phải nói lại (không có nút "Từ tiếp") → nói đúng → đạt
        var first = (await word.InnerTextAsync()).Trim();
        await SayAsync(page, "가나다라마");
        await Assertions.Expect(result).ToContainTextAsync("Chưa đạt");
        await Assertions.Expect(page.GetByTestId("speak-heard")).ToHaveTextAsync("가나다라마");
        await Assertions.Expect(page.GetByTestId("speak-next")).ToBeHiddenAsync();
        await Assertions.Expect(page.GetByTestId("speak-skip")).ToBeHiddenAsync();
        await SayAsync(page, first);
        await Assertions.Expect(page.GetByTestId("speak-percent")).ToHaveTextAsync("100%");
        await Assertions.Expect(page.GetByTestId("speak-verdict")).ToContainTextAsync("Xuất sắc");
        await page.GetByTestId("speak-next").ClickAsync();

        // Từ 2: 3 lần chưa đạt (1 lần không nghe thấy gì) → được bỏ qua
        await Assertions.Expect(word).Not.ToHaveTextAsync(first);
        await SayAsync(page, null); // không nghe thấy gì
        await Assertions.Expect(page.GetByTestId("speak-verdict")).ToContainTextAsync("Chưa nghe thấy");
        await SayAsync(page, "가나다라마");
        await Assertions.Expect(page.GetByTestId("speak-skip")).ToBeHiddenAsync();
        await SayAsync(page, "바사아자차");
        await page.GetByTestId("speak-skip").ClickAsync();

        // Từ 3, 4: đạt ngay
        for (var i = 0; i < 2; i++)
        {
            var text = (await word.InnerTextAsync()).Trim();
            await SayAsync(page, text);
            await Assertions.Expect(page.GetByTestId("speak-percent")).ToHaveTextAsync("100%");
            await page.GetByTestId("speak-next").ClickAsync();
        }

        var done = page.GetByTestId("speak-done");
        await Assertions.Expect(done).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("speak-score")).ToHaveTextAsync("2/4");
        await Assertions.Expect(done).ToContainTextAsync("Đạt sau khi nói lại: 1");
        await Assertions.Expect(done).ToContainTextAsync("Bỏ qua: 1");
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveTextAsync("★★☆"); // (2 + ½)/4
        (await page.EvaluateAsync<int>("() => JSON.parse(localStorage.getItem('hanbit.progress.v1')).games['do-uong/speak'].stars")).ShouldBe(2);
    }

    [Fact]
    public async Task Speak_UnsupportedBrowser_ShowsAdvice()
    {
        var page = await server.NewPageAsync();
        await page.AddInitScriptAsync("""
            Object.defineProperty(window, 'SpeechRecognition', { value: undefined, configurable: true });
            Object.defineProperty(window, 'webkitSpeechRecognition', { value: undefined, configurable: true });
            """);
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong/phat-am");

        await Assertions.Expect(page.GetByTestId("speak-unsupported")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("speak-record")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Speak_MicDenied_ShowsPermissionHelp()
    {
        var page = await server.NewPageAsync();
        await page.AddInitScriptAsync("""
            class Denied { start() { setTimeout(() => { this.onerror?.({ error: 'not-allowed' }); this.onend?.(); }, 10); } stop() {} }
            Object.defineProperty(window, 'SpeechRecognition', { value: Denied, configurable: true });
            """);
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong/phat-am");

        await page.GetByTestId("speak-record").ClickAsync();

        await Assertions.Expect(page.GetByTestId("speak-mic-error")).ToContainTextAsync("quyền dùng micro");
        await Assertions.Expect(page.GetByTestId("speak-result")).ToBeHiddenAsync();
    }
}
