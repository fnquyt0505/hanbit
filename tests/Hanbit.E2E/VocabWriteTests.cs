using Microsoft.Playwright;

namespace Hanbit.E2E;

/// <summary>Trò 4 — Viết tiếng Hàn (T12.4).</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class VocabWriteTests(WebServerFixture server)
{
    /// <summary>Chủ đề "Đồ uống": nghĩa → đáp án.</summary>
    private static readonly Dictionary<string, string> Drinks = new(StringComparer.Ordinal)
    {
        ["Nước"] = "물",
        ["Nước ép"] = "주스",
        ["Cà phê"] = "커피",
        ["Sữa"] = "우유",
    };

    [Fact]
    public async Task Write_WrongHintAndCorrect_CountsOutcomes()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 1280, Height = 800 });
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        await page.Locator("[data-game=viet]").GetByRole(AriaRole.Link, new() { Name = "Chơi" }).ClickAsync();

        var prompt = page.GetByTestId("write-prompt");
        var input = page.GetByTestId("write-input");
        await Assertions.Expect(prompt).Not.ToBeEmptyAsync();
        await Assertions.Expect(input).ToBeFocusedAsync();

        // Câu 1: gõ chữ Latin → sai, nhắc bật bàn phím Hàn, Enter sang câu tiếp
        await input.FillAsync("abc");
        await input.PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("write-result")).ToContainTextAsync("Chưa đúng");
        await Assertions.Expect(page.GetByTestId("write-diff")).ToContainTextAsync("Hãy gõ bằng chữ Hàn");
        await page.GetByTestId("write-next").ClickAsync();

        // Câu 2: dùng gợi ý rồi gõ đúng
        var vi = (await prompt.InnerTextAsync()).Trim();
        await page.GetByTestId("write-hint-button").ClickAsync();
        await Assertions.Expect(page.GetByTestId("write-hint")).ToContainTextAsync(Drinks[vi][..1]);
        await input.FillAsync(Drinks[vi]);
        await input.PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("write-result")).ToContainTextAsync("có dùng gợi ý");
        await input.PressAsync("Enter");

        // 2 câu còn lại + câu 1 hỏi lại: gõ đúng (có dấu cách thừa vẫn đúng)
        for (var i = 0; i < 3; i++)
        {
            vi = (await prompt.InnerTextAsync()).Trim();
            await input.FillAsync($" {Drinks[vi]} ");
            await page.GetByTestId("write-check").ClickAsync();
            await Assertions.Expect(page.GetByTestId("write-result")).ToContainTextAsync("Chính xác");
            await page.GetByTestId("write-next").ClickAsync();
        }

        var done = page.GetByTestId("write-done");
        await Assertions.Expect(done).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("write-score")).ToHaveTextAsync("2/4");
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveTextAsync("★★☆"); // (2 + ½ gợi ý)/4 → 2 sao (T12.5)
        await Assertions.Expect(done).ToContainTextAsync("Đúng nhờ gợi ý: 1");
        await Assertions.Expect(done).ToContainTextAsync("Sai: 1");
    }
}
