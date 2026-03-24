using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Objects.DTOs;

namespace EcoBuilder_api.Services.Interfaces
{
    public interface IMaterialService
    {
        Task<List<UserMaterialsModel>> GetMaterialsByUserId(Guid userId);
        Task<UserMaterialsModel> GetMaterialById(int id);
        Task<UserMaterialsModel> CreateMaterial(MaterialDTO materialDto);
        Task<UserMaterialsModel> UpdateMaterial(int id, MaterialDTO materialDto);
        Task<bool> DeleteMaterial(int id);
    }
}

