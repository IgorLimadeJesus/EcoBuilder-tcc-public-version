using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoBuilder_api.Services
{
    public class ProjectService : IProjectService
    {

        private readonly EcoBuilderDBContext _dbContext;

        public ProjectService(EcoBuilderDBContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<ProjectsModel>> GetProjectByUserId(Guid userId)
        {
            var projects = await _dbContext.Projects.Where(p => p.UserId == userId).ToListAsync();

            return projects;
        }

        public async Task<ProjectsModel> CreateProject(ProjectDTO projectDto)
        {
            var project = new ProjectsModel
            {
                Name = projectDto.Name,
                Description = projectDto.Description,
                Construction_area = projectDto.Construction_area,
                Location = projectDto.Location,
                UserId = projectDto.UserId
            };

            _dbContext.Projects.Add(project);
            await _dbContext.SaveChangesAsync();

            return project;
        }

        public async Task<bool> DeleteProject(int id)
        {
            var project = await GetProjectById(id);
            if (project == null)
            {
                return false;
            }

            _dbContext.Projects.Remove(project);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<List<ProjectsModel>> GetAllProjects()
        {
            return await _dbContext.Projects.ToListAsync();
        }

        public async Task<ProjectsModel> GetProjectById(int id)
        {
            return await _dbContext.Projects.FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<ProjectsModel> UpdateProject(int id, ProjectDTO projectDto)
        {
            var project = await GetProjectById(id);

            if (project == null)
            {
                return null;
            }

            project.Name = projectDto.Name;
            project.Description = projectDto.Description;
            project.Construction_area = projectDto.Construction_area;
            project.Location = projectDto.Location;

            await _dbContext.SaveChangesAsync();
            return project;
        }
    }
}