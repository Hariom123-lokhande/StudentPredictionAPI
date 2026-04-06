using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using StudentPredictionAPI.Data;
using StudentPredictionAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace StudentPredictionAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------
        // WEB UI ACTIONS (Redirects & Views)
        // ---------------------------------------------------------

        [HttpGet("/Account/Login")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Prediction");
            return View();
        }

        [HttpPost("/Account/Login")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Login([FromForm] LoginModel model)
        {
            if (!ModelState.IsValid) { ViewBag.Error = "Email and Password (6+ chars) are required"; return View(); }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == model.Username && !u.IsDeleted);
            if (user != null && BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                await SignInUser(model.Username, user.Id.ToString());
                return RedirectToAction("Index", "Prediction");
            }

            ViewBag.Error = "Invalid username or password";
            return View();
        }

        [HttpGet("/Account/Register")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Register() => View();

        [HttpPost("/Account/Register")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Register([FromForm] UserViewModel model)
        {
            if (!ModelState.IsValid) { ViewBag.Error = "Invalid email or 6+ char password"; return View(); }
            if (await _context.Users.AnyAsync(u => u.Username == model.Username)) { ViewBag.Error = "Username is already taken"; return View(); }

            var newUser = new User { Username = model.Username, PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password), CreatedDate = DateTime.Now, CreatedBy = model.Username, IsDeleted = false };
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return RedirectToAction("Login", "Account");
        }

        // ---------------------------------------------------------
        // API ACTIONS (Swagger - Returns JSON)
        // ---------------------------------------------------------

        [HttpPost("Login")]
        public async Task<IActionResult> LoginApi([FromBody] LoginModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == model.Username && !u.IsDeleted);
            if (user != null && BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                await SignInUser(model.Username, user.Id.ToString());
                return Ok(new { Message = "Login Successful" });
            }
            return Unauthorized(new { Error = "Invalid credentials" });
        }

        [HttpPost("Register")]
        public async Task<IActionResult> RegisterApi([FromBody] UserViewModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (await _context.Users.AnyAsync(u => u.Username == model.Username)) return BadRequest(new { Error = "Username taken" });
            
            var newUser = new User { Username = model.Username, PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password), CreatedDate = DateTime.Now, CreatedBy = model.Username, IsDeleted = false };
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return Ok(new { Message = "User Registered Successfully" });
        }

        [HttpGet("Logout")]
        [HttpGet("/Account/Logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        private async Task SignInUser(string username, string userId)
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.Role, "User"), new Claim(ClaimTypes.NameIdentifier, userId) };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));
        }
    }

    public class LoginModel 
    { 
        [Required][EmailAddress] public string Username { get; set; } 
        [Required][MinLength(6)] public string Password { get; set; } 
    }
    
    public class UserViewModel 
    { 
        [Required][EmailAddress] public string Username { get; set; } 
        [Required][MinLength(6)] public string Password { get; set; } 
    }
}
