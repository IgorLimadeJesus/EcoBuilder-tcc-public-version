using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoBuilder_api.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetCategoriesByUserId(Guid userId)
        {
            var categories = await _categoryService.GetCategoriesByUserId(userId);
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCategoryById(int id)
        {
            var category = await _categoryService.GetCategoryById(id);
            if (category == null) return NotFound("Categoria não encontrada");
            return Ok(category);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory([FromBody] CategoryDTO categoryDto)
        {
            if (categoryDto == null) return BadRequest();
            var created = await _categoryService.CreateCategory(categoryDto);
            return CreatedAtAction(nameof(GetCategoryById), new { id = created.Id }, created);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CategoryDTO categoryDto)
        {
            if (categoryDto == null) return BadRequest();
            var updated = await _categoryService.UpdateCategory(id, categoryDto);
            if (updated == null) return NotFound("Categoria não encontrada");
            return Ok(updated);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var success = await _categoryService.DeleteCategory(id);
            if (!success) return NotFound("Categoria não encontrada");
            return NoContent();
        }
    }
}

