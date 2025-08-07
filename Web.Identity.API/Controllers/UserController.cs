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
    private readonly IMapper _mapper;

    public UserController(
        IConfiguration configuration, 
        UserManager<User> userManager,
        SignInManager<User> signInManager, 
        IMapper mapper)
    {
        _configuration = configuration;
        _userManager = userManager;
        _signInManager = signInManager;
        _mapper = mapper;
    }
    
    [HttpPost]
    public async Task<IActionResult> Register(UserDto userDto)
    {
        try
        {
            var user = await _userManager.FindByNameAsync(userDto.FullName);

            if (user != null)
            {
                user = new User
                {
                    FullName = userDto.FullName,
                    Email = userDto.Email
                };
            
                var result = await _userManager.CreateAsync(user, userDto.Password);
            
                if (result.Succeeded)
                {
                    var appUser = await _userManager.Users
                        .FirstOrDefaultAsync(u => u.NormalizedUserName!.Equals(user.FullName, StringComparison.CurrentCultureIgnoreCase));
                    
                    var token = GenerateJWT(appUser).Result;
                    var confimationEmail = Url.Action("ConfirmEmail", "User",
                        new { token = token, email = user.Email }, Request.Scheme);
                
                    await System.IO.File.WriteAllTextAsync("confirmationEmail.txt", confimationEmail);
                }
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