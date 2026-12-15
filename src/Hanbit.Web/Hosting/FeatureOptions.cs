using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;

namespace Hanbit.Web.Hosting;

/// <summary>Tính năng có thể tạm ẩn với người dùng (hiện "Sắp ra mắt").</summary>
public enum Feature
{
    /// <summary>Bài học: <c>/learn/**</c>, <c>/api/lessons/**</c>.</summary>
    Lessons,

    /// <summary>Ôn tập SRS: <c>/review</c>, <c>/api/reviews/**</c>.</summary>
    Review,
}

/// <summary>
/// Bật/tắt tính năng (mục <c>Features</c> trong cấu hình). Chốt 2026-12-15: người dùng chưa mở "Bài học" và "Ôn tập" →
/// production tắt (<c>appsettings.json</c>), môi trường Development (máy dev + test) bật. Mở lại: đặt <c>Features__Lessons=true</c> /
/// <c>Features__Review=true</c> (biến môi trường Render) hoặc sửa <c>appsettings.json</c>.
/// </summary>
public sealed class FeatureOptions
{
    public const string SectionName = "Features";

    public bool Lessons { get; set; }

    public bool Review { get; set; }

    public bool IsEnabled(Feature feature) => feature switch
    {
        Feature.Lessons => Lessons,
        Feature.Review => Review,
        _ => false,
    };
}

/// <summary>
/// Chặn controller khi tính năng tắt: trang → "Sắp ra mắt" (200, noindex), API → 404.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiresFeatureAttribute(Feature feature) : Attribute, IFilterFactory
{
    public Feature Feature { get; } = feature;

    public bool IsReusable => false;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) =>
        new FeatureGateFilter(Feature, serviceProvider.GetRequiredService<IOptionsSnapshot<FeatureOptions>>().Value);

    private sealed class FeatureGateFilter(Feature feature, FeatureOptions options) : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (options.IsEnabled(feature))
            {
                return;
            }

            if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
            {
                context.Result = new NotFoundResult();
                return;
            }

            var viewData = new ViewDataDictionary(
                new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), context.ModelState)
            {
                Model = feature,
            };
            context.Result = new ViewResult { ViewName = "ComingSoon", ViewData = viewData };
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
