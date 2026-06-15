using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using AttendPro.API.Data;
using AttendPro.API.Utilities;
using AttendPro.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AttendPro.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AttendProDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(AttendProDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Email and Password are required.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null || !PasswordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                return Unauthorized("Invalid email or password.");
            }

            if (user.Status == UserStatus.Inactive)
            {
                return BadRequest("Your account is deactivated. Please contact administration.");
            }

            var token = GenerateJwtToken(user);

            return Ok(new LoginResponse
            {
                Token = token,
                UserId = user.UserId,
                EmployeeId = user.EmployeeId,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Status = user.Status,
                Department = user.Department
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) ||
                string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.EmployeeId))
            {
                return BadRequest("All fields are required.");
            }

            // Check if email already exists
            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest("Email is already registered.");
            }

            // Check if employee ID already exists
            if (await _context.Users.AnyAsync(u => u.EmployeeId == request.EmployeeId))
            {
                return BadRequest("Employee ID is already in use.");
            }

            var newUser = new User
            {
                EmployeeId = request.EmployeeId,
                Name = request.Name,
                Email = request.Email,
                PasswordHash = PasswordHasher.HashPassword(request.Password),
                Department = request.Department,
                Role = UserRole.Employee, // Users registered this way are always regular employees
                Status = UserStatus.Active,
                LeaveBalance = 15 // Standard starting leave balance
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            return Ok("Registration successful! You can now log in.");
        }

        private string GenerateJwtToken(User user)
        {
            var jwtKey = _configuration["Jwt:Key"] ?? "AttendProSuperSecretJWTKey1234567890!";
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(jwtKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString()),
                    new Claim("EmployeeId", user.EmployeeId),
                    new Claim("Department", user.Department)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                Issuer = _configuration["Jwt:Issuer"] ?? "AttendProAPI",
                Audience = _configuration["Jwt:Audience"] ?? "AttendProClient",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
