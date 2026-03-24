using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Objects.DTOs;

namespace EcoBuilder_api.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<List<UserCategorysModel>> GetCategoriesByUserId(Guid userId);
        Task<UserCategorysModel> GetCategoryById(int id);
        Task<UserCategorysModel> CreateCategory(CategoryDTO categoryDto);
        Task<UserCategorysModel> UpdateCategory(int id, CategoryDTO categoryDto);
        Task<bool> DeleteCategory(int id);
    }
}

