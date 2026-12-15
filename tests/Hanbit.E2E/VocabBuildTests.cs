using System.Text.RegularExpressions;

using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>Trò 3 — Nghe và xếp chữ (T12.3).</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class VocabBuildTests(WebServerFixture server)
{
    /// <summary>Chủ đề "Đồ uống": nghĩa → khối đáp án (물 một âm tiết → phụ âm/nguyên âm).</summary>
    private static readonly Dictionary<string, string[]> Drinks = new(StringComparer.Ordinal)
    {
        ["Nước"] = ["ㅁ", "ㅜ", "ㄹ"],
        ["Nước ép"] = ["주", "스"],
        ["Cà phê"] = ["커", "피"],
        ["Sữa"] = ["우", "유"],
    };

    private static Regex Exact(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    private static async Task PickAsync(IPage page, IEnumerable<string> blocks)
    {
        foreach (var block in blocks)
        {
            await page.Locator("[data-testid=build-block]:not([disabled])").Filter(new() { HasTextRegex = Exact(block) }).First.ClickAsync();
        }
    }

    [Fact]
    public async Task Build_WrongFirstThenRetried_ScoresFirstTryOnly()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 390, Height = 844 });
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        await page.Locator("[data-game=xep-chu]").GetByRole(AriaRole.Link, new() { Name = "Chơi" }).ClickAsync();

        var prompt = page.GetByTestId("build-prompt");
        await Assertions.Expect(prompt).ToBeVisibleAsync();

        // Câu 1: xếp ngược → sai, hiện đáp án
        var first = (await prompt.InnerTextAsync()).Trim();
        await PickAsync(page, Drinks[first].Reverse());
        await page.GetByTestId("build-check").ClickAsync();
        await Assertions.Expect(page.GetByTestId("build-result")).ToContainTextAsync("Chưa đúng");
        await Assertions.Expect(page.GetByTestId("build-expected")).ToHaveTextAsync(first == "Nước" ? "물" : string.Concat(Drinks[first]));
        await page.GetByTestId("build-next").ClickAsync();

        // 3 câu còn lại + câu 1 hỏi lại: đúng hết. Thử bỏ 1 khối rồi chọn lại.
        for (var i = 0; i < 4; i++)
        {
            var vi = (await prompt.InnerTextAsync()).Trim();
            if (i == 0)
            {
                await PickAsync(page, Drinks[vi].Take(1));
                await page.GetByTestId("build-slot").First.ClickAsync(); // bỏ khối vừa chọn
                await Assertions.Expect(page.GetByTestId("build-check")).ToBeDisabledAsync();
            }

            await PickAsync(page, Drinks[vi]);
            await page.GetByTestId("build-check").ClickAsync();
            await Assertions.Expect(page.GetByTestId("build-result")).ToContainTextAsync("Chính xác");
            await page.GetByTestId("build-next").ClickAsync();
        }

        await Assertions.Expect(page.GetByTestId("build-done")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("build-score")).ToHaveTextAsync("3/4");
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveTextAsync("★★☆"); // 3/4 = 75% → 2 sao (T12.5)
        (await page.GetByTestId("build-done").InnerTextAsync()).ShouldContain(first);
    }
}
