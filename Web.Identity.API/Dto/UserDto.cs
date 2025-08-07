using System.ComponentModel.DataAnnotations;

namespace WebApp.Identity.Dto;

public class UserDto
{
    public string FullName { get; set; }
    public string Email { get; set; }
    
    [DataType(DataType.Password)]
    public string Password { get; set; }
    
    [Compare("Password", ErrorMessage = "Senhas não coincidem.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; }
}