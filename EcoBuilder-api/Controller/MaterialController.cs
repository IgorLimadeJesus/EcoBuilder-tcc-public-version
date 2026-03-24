using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoBuilder_api.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MaterialController : ControllerBase
    {
        private readonly IMaterialService _materialService;

        public MaterialController(IMaterialService materialService)
        {
            _materialService = materialService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetMaterialsByUserId(Guid userId)
        {
            var materials = await _materialService.GetMaterialsByUserId(userId);
            return Ok(materials);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetMaterialById(int id)
        {
            var material = await _materialService.GetMaterialById(id);
            if (material == null) return NotFound("Material não encontrado");
            return Ok(material);
        }

        [HttpPost]
        public async Task<IActionResult> CreateMaterial([FromBody] MaterialDTO materialDto)
        {
            if (materialDto == null) return BadRequest();
            var created = await _materialService.CreateMaterial(materialDto);
            return CreatedAtAction(nameof(GetMaterialById), new { id = created.Id }, created);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> UpdateMaterial(int id, [FromBody] MaterialDTO materialDto)
        {
            if (materialDto == null) return BadRequest();
            var updated = await _materialService.UpdateMaterial(id, materialDto);
            if (updated == null) return NotFound("Material não encontrado");
            return Ok(updated);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMaterial(int id)
        {
            var success = await _materialService.DeleteMaterial(id);
            if (!success) return NotFound("Material não encontrado");
            return NoContent();
        }
    }
}

