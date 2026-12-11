using VetClinic.Models.Entities;

namespace VetClinic.Services;

public interface IApiTokenService
{
    Task<string> CreateTokenAsync(ApplicationUser user);
    Task<bool> HasTokenAsync(ApplicationUser user);
    Task DeleteTokenAsync(ApplicationUser user);
    Task<ApplicationUser?> FindUserAsync(string token);
}
