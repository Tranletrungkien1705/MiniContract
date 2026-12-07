using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

public class HomeController : Controller
{
    public IActionResult Index([FromServices] IWebHostEnvironment env)
        => PhysicalFile(Path.Combine(env.WebRootPath, "index.html"), "text/html; charset=utf-8");   // SPA React trực tiếp ở "/"
}

public class LegacyController(IContractService svc) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Dash = await svc.DashboardAsync();
        ViewBag.Recent = await svc.ListAsync(null, null);
        return View("~/Views/Home/Index.cshtml");
    }
}
