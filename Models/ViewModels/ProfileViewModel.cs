namespace VetClinic.Models.ViewModels;

public class ProfileViewModel
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Roles { get; set; } = "";
    public bool HasToken { get; set; }
    public string? NewToken { get; set; }
    public string McpUrl { get; set; } = "";
}
