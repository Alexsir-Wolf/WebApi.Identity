using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Web.Identity.Domain;
using WebApp.Identity.Dto;

namespace WebApp.Identity.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;

    public UserController(
        IConfiguration configuration, 
        UserManager<User> userManager,
        SignInManager<User> signInManager)
    {
        _configuration = configuration;
        _userManager = userManager;
        _signInManager = signInManager;
    }
    
    [HttpPost]
    public async Task<IActionResult> Register(UserDto userDto)
    {
        try
        {
            var user = await _userManager.FindByEmailAsync(userDto.Email);

            if (user == null)
            {
                user = new User
                {
                    FullName = userDto.FullName,
                    Email = userDto.Email,
                    UserName = userDto.Email.ToLower()
                };
            
                var result = await _userManager.CreateAsync(user, userDto.Password);
            
                if (result.Succeeded)
                {
                    return Ok(new
                    {
                        Message = "User created successfully",
                        user = new UserDto
                        {
                            FullName = user.FullName,
                            Email = user.Email
                        }
                    });
                }
            }

            return Unauthorized();
        }
        catch (Exception ex)
        {
            return this.StatusCode(StatusCodes.Status500InternalServerError, $"ERROR: {ex.Message}");
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(UserLoginDto userLoginDto)
    {
        try
        {
            var user = await _userManager.FindByEmailAsync(userLoginDto.Email);
            
            if (user == null)
            {
                return NotFound();
            }
            
            var result = await _signInManager.CheckPasswordSignInAsync(user, userLoginDto.Password, false);

            if (result.Succeeded)
            {
                var appUser = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.NormalizedEmail!.Equals(
                        user.Email, 
                        StringComparison.CurrentCultureIgnoreCase));
                
                return Ok(new
                {
                    Message = "User login successfully",
                    user = new UserDto
                    {
                        FullName = appUser.FullName,
                        Email = appUser.Email
                    },
                    token = await GenerateJWT(appUser)
                });
            }

            return Unauthorized();
        }
        catch (Exception ex)
        {
            return this.StatusCode(StatusCodes.Status500InternalServerError, $"ERROR: {ex.Message}");
        }
    }


    private async Task<string> GenerateJWT(User user)
    {
        try
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()!),
                new Claim(ClaimTypes.Name, user.Email!)
            };

            var roles = await _userManager.GetRolesAsync(user);
            
            claims = roles.Select(role => new Claim(ClaimTypes.Role, role)).ToList();
            
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["AppSettings:Token:SecretKey"]!));
            
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);
            
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddHours(2),
                SigningCredentials = creds,
                Issuer = _configuration["AppSettings:Token:Issuer"],
                Audience = _configuration["AppSettings:Token:Audience"]
            };
            
            var tokenHandler = new JwtSecurityTokenHandler();
            
            var token = tokenHandler.CreateToken(tokenDescriptor);
            
            return tokenHandler.WriteToken(token);
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }
}