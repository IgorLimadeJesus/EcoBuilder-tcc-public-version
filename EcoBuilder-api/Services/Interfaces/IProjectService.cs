using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Objects.DTOs;

namespace EcoBuilder_api.Services.Interfaces
{
    public interface IProjectService
    {
        Task<List<ProjectsModel>> GetAllProjects();
        Task<ProjectsModel> GetProjectById(int id);
        Task<List<ProjectsModel>> GetProjectByUserId(Guid userId);
        Task<ProjectsModel> CreateProject(ProjectDTO projectDto);
        Task<ProjectsModel> UpdateProject(int id, ProjectDTO projectDto);
        Task<bool> DeleteProject(int id);
    }
}