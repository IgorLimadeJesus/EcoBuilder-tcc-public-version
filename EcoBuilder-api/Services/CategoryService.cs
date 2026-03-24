using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoBuilder_api.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly EcoBuilderDBContext _dbContext;

        public CategoryService(EcoBuilderDBContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<UserCategorysModel>> GetCategoriesByUserId(Guid userId)
        {
            return await _dbContext.Categorys
                .Where(c => c.UserId == userId)
                .ToListAsync();
        }

        public async Task<UserCategorysModel> GetCategoryById(int id)
        {
            return await _dbContext.Categorys.FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<UserCategorysModel> CreateCategory(CategoryDTO categoryDto)
        {
            var category = new UserCategorysModel
            {
                Name = categoryDto.Name,
                Description = categoryDto.Description,
                Created_at = DateTime.UtcNow,
                UserId = categoryDto.UserId
            };

            _dbContext.Categorys.Add(category);
            await _dbContext.SaveChangesAsync();

            return category;
        }

        public async Task<UserCategorysModel> UpdateCategory(int id, CategoryDTO categoryDto)
        {
            var category = await GetCategoryById(id);
            if (category == null) return null;

            category.Name = categoryDto.Name;
            category.Description = categoryDto.Description;

            await _dbContext.SaveChangesAsync();
            return category;
        }

        public async Task<bool> DeleteCategory(int id)
        {
            var category = await GetCategoryById(id);
            if (category == null) return false;

            _dbContext.Categorys.Remove(category);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}

