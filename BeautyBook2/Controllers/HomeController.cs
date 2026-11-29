using System.Diagnostics;
using BeautyBook.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BeautyBook.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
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