using Microsoft.AspNetCore.Mvc;
using AuthenficationComplete.Data;
using AuthenficationComplete.Models;
using AuthenficationComplete.Services;
using BCrypt.Net;


namespace AuthenficationComplete.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly TokenService _tokenService;

        public AuthController(AppDbContext db, TokenService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] User user)
        {
            if (_db.Users.Any(u => u.Email == user.Email))
                return BadRequest("Email déjà utilisé");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.PasswordHash);
            _db.Users.Add(user);
            _db.SaveChanges();

            return Ok(new { message = "Utilisateur créé" });
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] User credentials)
        {
            var user = _db.Users.FirstOrDefault(u => u.Email == credentials.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(credentials.PasswordHash, user.PasswordHash))
                return Unauthorized("Email ou mot de passe invalide");

            var accessToken = _tokenService.CreateAccessToken(user);
            var refreshToken = _tokenService.CreateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            _db.SaveChanges();

            // mettre les tokens dans les cookies
            Response.Cookies.Append("accessToken", accessToken, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict });
            Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict });

            return Ok(new { message = "Connecté" });
        }
    }
}
