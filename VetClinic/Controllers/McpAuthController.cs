using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Owner")]
    public class McpAuthController : Controller
    {
        private readonly IWebHostEnvironment _environment;

        public McpAuthController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // POST: McpAuth/GenerateToken
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult GenerateToken()
        {
            // Manual token generation is available only during development.
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            // Issue a bearer token using the authenticated owner's identity.
            return SignIn(User, "McpBearer");
        }
    }
}