using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoBuilder_api.Services
{
    public class MaterialService : IMaterialService
    {
        private readonly EcoBuilderDBContext _dbContext;

        public MaterialService(EcoBuilderDBContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<UserMaterialsModel>> GetMaterialsByUserId(Guid userId)
        {
            return await _dbContext.Materials
                .Where(m => m.UserId == userId)
                .ToListAsync();
        }

        public async Task<UserMaterialsModel> GetMaterialById(int id)
        {
            return await _dbContext.Materials.FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task<UserMaterialsModel> CreateMaterial(MaterialDTO materialDto)
        {
            var material = new UserMaterialsModel
            {
                Name = materialDto.Name,
                Unit = materialDto.Unit,
                Emission_factor = materialDto.Emission_factor,
                Source = materialDto.Source,
                Density = materialDto.Density,
                Created_at = DateTime.UtcNow,
                UserId = materialDto.UserId
            };

            _dbContext.Materials.Add(material);
            await _dbContext.SaveChangesAsync();

            return material;
        }

        public async Task<UserMaterialsModel> UpdateMaterial(int id, MaterialDTO materialDto)
        {
            var material = await GetMaterialById(id);
            if (material == null) return null;

            material.Name = materialDto.Name;
            material.Unit = materialDto.Unit;
            material.Emission_factor = materialDto.Emission_factor;
            material.Source = materialDto.Source;
            material.Density = materialDto.Density;

            await _dbContext.SaveChangesAsync();
            return material;
        }

        public async Task<bool> DeleteMaterial(int id)
        {
            var material = await GetMaterialById(id);
            if (material == null) return false;

            _dbContext.Materials.Remove(material);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}

