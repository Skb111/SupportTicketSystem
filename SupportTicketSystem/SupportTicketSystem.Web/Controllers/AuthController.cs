using SupportTicketSystem.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Web.Controllers;

public class AuthController : Controller
{
    private readonly IAppDbContext _db;
    private readonly IPasswordService _pwd;

    public AuthController(IAppDbContext db, IPasswordService pwd)
    {
        _db = db;
        _pwd = pwd;
    }

    [HttpGet] public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !_pwd.Verify(password, user.PasswordHash))
        {
            ViewBag.Error = "Invalid email or password";
            return View();
        }

        HttpContext.Session.SetString("UserId", user.Id);
        HttpContext.Session.SetString("UserEmail", user.Email);
        HttpContext.Session.SetString("UserName", user.FullName);
        HttpContext.Session.SetString("UserRole", user.Role.ToString());
        HttpContext.Session.SetInt32("UserTeamId", user.TeamId ?? 0);

        return RedirectToAction("Index", "Tickets");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}