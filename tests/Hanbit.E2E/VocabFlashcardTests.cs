using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>Trò 1 — Flashcard ôn từ theo chủ đề (T12.1).</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class VocabFlashcardTests(WebServerFixture server)
{
    [Fact]
    public async Task Flashcard_FlipRememberAndRequeue_FinishesWithMissedList()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 1280, Height = 800 });
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong");
        await page.Locator("[data-game=flashcard]").GetByRole(AriaRole.Link, new() { Name = "Chơi" }).ClickAsync();

        var front = page.GetByTestId("flashcard-front");
        await Assertions.Expect(front).ToHaveTextAsync("물");
        await Assertions.Expect(page.GetByTestId("flashcard-back")).ToBeHiddenAsync();

        // Thẻ 1 (물): lật → chưa nhớ → về cuối hàng
        await page.GetByTestId("flashcard-flip").ClickAsync();
        await Assertions.Expect(page.GetByTestId("flashcard-back")).ToContainTextAsync("Nước");
        await page.GetByTestId("flashcard-again").ClickAsync();
        await Assertions.Expect(front).ToHaveTextAsync("주스");

        // 3 thẻ còn lại nhớ ngay — dùng phím tắt cho 1 thẻ
        await page.GetByTestId("flashcard-flip").ClickAsync();
        await page.GetByTestId("flashcard-known").ClickAsync();
        await page.GetByTestId("flashcard-flip").ClickAsync();
        await page.GetByTestId("flashcard-known").ClickAsync();
        await page.Keyboard.PressAsync("ArrowRight"); // chưa lật → không tính
        await Assertions.Expect(front).ToHaveTextAsync("우유");
        await page.EvaluateAsync("() => document.activeElement?.blur()");
        await page.Keyboard.PressAsync("Space");
        await page.Keyboard.PressAsync("ArrowRight");

        // 물 quay lại → nhớ
        await Assertions.Expect(front).ToHaveTextAsync("물");
        await page.GetByTestId("flashcard-flip").ClickAsync();
        await page.GetByTestId("flashcard-known").ClickAsync();

        var done = page.GetByTestId("flashcard-done");
        await Assertions.Expect(done).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("flashcard-first-try")).ToHaveTextAsync("3/4");
        await Assertions.Expect(page.GetByTestId("game-stars-value")).ToHaveTextAsync("★★☆"); // lượt đủ 4 thẻ, 3/4 → 2 sao (T12.5)
        await Assertions.Expect(done).ToContainTextAsync("물");

        // Ôn lại thẻ chưa nhớ → lượt chỉ 1 thẻ
        await page.GetByTestId("flashcard-retry-missed").ClickAsync();
        await Assertions.Expect(front).ToHaveTextAsync("물");
        await Assertions.Expect(page.GetByTestId("flashcard-count")).ToHaveTextAsync("0/1");
    }

    [Fact]
    public async Task Flashcard_Reverse_ShowsMeaningFirst()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 390, Height = 844 });
        await page.GotoAsync($"{server.BaseUrl}/tu-vung/do-uong/flashcard");

        await page.GetByTestId("flashcard-reverse").ClickAsync();

        await Assertions.Expect(page.GetByTestId("flashcard-front-vi")).ToHaveTextAsync("Nước");
        await Assertions.Expect(page.GetByTestId("flashcard-front")).ToBeHiddenAsync();
        (await page.GetByTestId("flashcard-reverse").GetAttributeAsync("aria-pressed")).ShouldBe("true");
        await page.GetByTestId("flashcard-card").ClickAsync();
        await Assertions.Expect(page.GetByTestId("flashcard-back")).ToContainTextAsync("물");
    }
}
