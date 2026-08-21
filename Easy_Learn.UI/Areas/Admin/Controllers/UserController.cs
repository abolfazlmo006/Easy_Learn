using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.UI.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly IClient _client;
        public UserController(IClient client)
        {
            _client = client;
        }

        public ActionResult Index()
        {
            // TODO: Add GetAllUsers endpoint to WebApi for full user management
            return View();
        }
    }
}
