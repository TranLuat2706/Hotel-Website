using Microsoft.AspNetCore.Mvc;

namespace HotelBookingSystem.Controllers
{
    public class BlogController : Controller
    {
        public IActionResult Index() => View();
    }
}
