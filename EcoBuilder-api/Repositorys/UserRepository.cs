using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Repositorys.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoBuilder_api.Repositorys;

public class UserRepository : IUserRepository
{
    private readonly EcoBuilderDBContext _dbcontext;
    
    public UserRepository(EcoBuilderDBContext dbcontext)
    {
        _dbcontext = dbcontext;
    }
    
    public async Task<UserModel> CreateUser(UserModel user)
    {
        user.id = Guid.NewGuid();
        _dbcontext.Users.Add(user);
        await _dbcontext.SaveChangesAsync();
        return user;
    }

    public async Task<UserModel> GetUserByEmail(string email)
    {
        return await _dbcontext.Users.FirstOrDefaultAsync(u => u.email == email);
    }

    public async Task<UserModel> GetUserById(Guid id)
    {
        return await _dbcontext.Users.FirstOrDefaultAsync(u => u.id == id);
    }
}