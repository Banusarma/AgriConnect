using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Client.Controllers
{
    public class HomeController : Controller
    {
           public IActionResult Index()
        {
            return View();
        }
    }
}
