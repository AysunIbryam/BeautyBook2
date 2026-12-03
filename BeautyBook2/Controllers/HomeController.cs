using System.Diagnostics;
using BeautyBook.Services.Core.Contracts;
using BeautyBook.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BeautyBook.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ISalonServiceService serviceService;

        public HomeController(
            ILogger<HomeController> logger,
            ISalonServiceService serviceService)
        {
            _logger = logger;
            this.serviceService = serviceService;
        }

        public async Task<IActionResult> Index()
        {
            var services = await serviceService.GetAllAsync();

            return View(services);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // Used by the exception handler for unhandled exceptions (500).
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View("ServerError", CreateErrorModel());
        }

        // Used by the status code pages middleware (404 and other errors).
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult HttpStatus(int code)
        {
            return code switch
            {
                404 => View("NotFound"),
                403 => View("AccessDenied"),
                _ => View("ServerError", CreateErrorModel())
            };
        }

        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;

            return View();
        }

        private static ErrorViewModel CreateErrorModel()
        {
            return new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? Guid.NewGuid().ToString()
            };
        }
    }
}