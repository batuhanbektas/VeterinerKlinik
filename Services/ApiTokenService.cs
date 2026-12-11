using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public class ApiTokenService : IApiTokenService
{
    private const string Provider = "VetClinicMcp";
    private const string TokenName = "ApiToken";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public ApiTokenService(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<string> CreateTokenAsync(ApplicationUser user)
    {
        var token = "vc_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();

        await _userManager.SetAuthenticationTokenAsync(user, Provider, TokenName, Hash(token));
        return token;
    }

    public async Task<bool> HasTokenAsync(ApplicationUser user)
    {
        var value = await _userManager.GetAuthenticationTokenAsync(user, Provider, TokenName);
        return value != null;
    }

    public async Task DeleteTokenAsync(ApplicationUser user)
    {
        await _userManager.RemoveAuthenticationTokenAsync(user, Provider, TokenName);
    }

    public async Task<ApplicationUser?> FindUserAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var hash = Hash(token.Trim());

        var userId = await _context.UserTokens
            .Where(t => t.LoginProvider == Provider && t.Name == TokenName && t.Value == hash)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();

        if (userId == null)
            return null;

        return await _userManager.FindByIdAsync(userId);
    }

    private static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
