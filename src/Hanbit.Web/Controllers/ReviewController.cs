using Hanbit.Web.Hosting;

using Microsoft.AspNetCore.Mvc;

namespace Hanbit.Web.Controllers;

/// <summary>Trang ôn tập SRS — thẻ nằm ở localStorage nên trang render khung, review-session.js tải thẻ đến hạn.</summary>
[Route("review")]
[RequiresFeature(Feature.Review)]
public sealed class ReviewController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
