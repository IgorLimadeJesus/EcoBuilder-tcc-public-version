using EcoBuilder_api.Objects.Models;

namespace EcoBuilder_api.Repositorys.Interfaces;

public interface IUserRepository
{
    Task<UserModel> CreateUser(UserModel user);
    Task<UserModel?> GetUserByEmail(string email);
    Task<UserModel?> GetUserById(Guid id);
    Task UpdateIsSubscriber(Guid userId, bool isSubscriber);
}

