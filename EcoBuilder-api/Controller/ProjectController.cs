using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace EcoBuilder_api.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProjectController : ControllerBase 
    {
        private readonly IProjectService _projectService;

        public ProjectController(IProjectService projectService)
        {
            _projectService = projectService;
        }

        [HttpGet("projects")]
        public async Task<IActionResult> GetAllProjects()
        {
            var projects = await _projectService.GetAllProjects();
            return Ok(projects);
        }

        [HttpGet("projects/{id}")]
        public async Task<IActionResult> GetProjectById(int id)
        {
            var project = await _projectService.GetProjectById(id);
            if (project == null)
            {
                return NotFound();
            }
            return Ok(project);
        }

        [HttpPost("projects")]
        public async Task<IActionResult> CreateProject([FromBody] ProjectDTO project)
        {
            if (project == null)
            {
                return BadRequest();
            }

            var createdProject = await _projectService.CreateProject(project);
            return CreatedAtAction(nameof(GetProjectById), new { id = createdProject.Id }, createdProject);
        }

        [HttpDelete("projects/delete/{id}")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            var success = await _projectService.DeleteProject(id);
            if (!success)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpPatch("projects/update/{id}")]
        public async Task<IActionResult> UpdateProject(int id, [FromBody] ProjectDTO project)
        {
            if (project == null)
            {
                return BadRequest();
            }

            var updatedProject = await _projectService.UpdateProject(id, project);
            if (updatedProject == null)
            {
                return NotFound();
            }

            return Ok(updatedProject);
        }

        [HttpGet("projects/{id}/users")]
        public async Task<IActionResult> GetProjectUsers(Guid id)
        {
            var projects = await _projectService.GetProjectByUserId(id);
            
            return Ok(projects);
        }

    }
}