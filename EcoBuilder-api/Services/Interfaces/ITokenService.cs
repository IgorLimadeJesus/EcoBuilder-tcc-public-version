using EcoBuilder_api.Objects.Models;

namespace EcoBuilder_api.Services.Interfaces;

public interface ITokenService
{
    Task<string> GenerateToken(UserModel user);
}