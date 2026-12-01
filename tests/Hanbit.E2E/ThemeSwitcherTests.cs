using Microsoft.Playwright;

using Shouldly;

namespace Hanbit.E2E;

/// <summary>Bộ chọn sáng/tối trên mọi trang: sidebar (desktop), nút đổi vòng ở header (mobile), mục "Giao diện" ở hồ sơ.</summary>
[Collection(WebServerCollection.Name)]
[Trait("Category", "E2E")]
public class ThemeSwitcherTests(WebServerFixture server)
{
    private static Task<string?> ThemeAsync(IPage page) => page.Locator("html").GetAttributeAsync("data-theme");

    [Fact]
    public async Task Sidebar_SelectDark_AppliesAndPersistsAcrossPages()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 1280, Height = 800 });
        await page.GotoAsync($"{server.BaseUrl}/dashboard");

        await page.GetByTestId("sidebar-theme-dark").ClickAsync();
        (await ThemeAsync(page)).ShouldBe("dark");
        (await page.GetByTestId("sidebar-theme-dark").GetAttributeAsync("aria-checked")).ShouldBe("true");

        await page.GotoAsync($"{server.BaseUrl}/learn");
        (await ThemeAsync(page)).ShouldBe("dark");
        (await page.GetByTestId("sidebar-theme-dark").GetAttributeAsync("aria-checked")).ShouldBe("true");

        await page.GetByTestId("sidebar-theme-system").ClickAsync();
        (await ThemeAsync(page)).ShouldBeNull();
    }

    [Fact]
    public async Task HeaderToggle_OnMobile_CyclesSystemLightDark()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 390, Height = 844 });
        await page.GotoAsync($"{server.BaseUrl}/dashboard");
        var toggle = page.GetByTestId("header-theme-toggle");

        await toggle.ClickAsync();
        (await ThemeAsync(page)).ShouldBe("light");
        await toggle.ClickAsync();
        (await ThemeAsync(page)).ShouldBe("dark");
        (await toggle.GetAttributeAsync("aria-label")).ShouldBe("Giao diện: Tối. Bấm để đổi");
        await toggle.ClickAsync();
        (await ThemeAsync(page)).ShouldBeNull();
    }

    [Fact]
    public async Task ProfileSection_ChangesTheme_AndSidebarFollows()
    {
        var page = await server.NewPageAsync(ColorScheme.Light, new ViewportSize { Width = 1280, Height = 800 });
        await page.GotoAsync($"{server.BaseUrl}/profile");

        await page.GetByTestId("theme-settings").GetByTestId("theme-dark").ClickAsync();

        (await ThemeAsync(page)).ShouldBe("dark");
        await Assertions.Expect(page.GetByTestId("sidebar-theme-dark")).ToHaveAttributeAsync("aria-checked", "true");
    }
}
