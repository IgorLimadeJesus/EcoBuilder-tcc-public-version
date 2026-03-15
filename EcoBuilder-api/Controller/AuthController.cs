using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Repositorys.Interfaces;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EcoBuilder_api.Controller;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly EcoBuilderDBContext _dbContext;
    private readonly ITokenService _tokenService;
    
    public AuthController(IUserRepository userRepository, EcoBuilderDBContext dbContext, ITokenService tokenService)
    {
        _userRepository = userRepository;
        _dbContext = dbContext;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserDTO userDto)
    {
        try
        {
            if (await _userRepository.GetUserByEmail(userDto.email) != null)
            {
                return BadRequest("Email já está em uso");
            }
            
            var senhaHash = BCrypt.Net.BCrypt.HashPassword(userDto.password_hash);
            
            var userModel = new UserModel
            {
                name = userDto.name,
                email = userDto.email,
                password_hash = senhaHash,
                isSubscriber = false,
                empresa = userDto.empresa
            };
            
            await _userRepository.CreateUser(userModel);
            return Ok("Usuário registrado com sucesso");
            
        }
        catch (Exception e)
        {
            return StatusCode(500, $"Erro ao registrar usuário: {e.Message}");
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO login)
    {
        var user = await _userRepository.GetUserByEmail(login.email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(login.password, user.password_hash))
        {
            return Unauthorized("Credenciais inválidas");
        }

        var token = await _tokenService.GenerateToken(user);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = HttpContext.Request.Headers["User-Agent"].ToString();

        _dbContext.Sessions.Add(new SessionsModel
        {
            Id = Guid.NewGuid(),
            UserId = user.id,
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(2),
            IpAddress = ip,
            UserAgent = ua
        });

        await _dbContext.SaveChangesAsync();

        Response.Cookies.Append("ecobuilder_token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure   = true,
            SameSite = SameSiteMode.Strict,
            Expires  = DateTime.UtcNow.AddHours(2)
        });

        return Ok(new
        {
            message = "Login realizado com sucesso",
            userId = user.id
        });

    }

    [HttpGet("id/{id}")]
    public async Task<ActionResult<UserModel>> GetUserById(Guid id)
    {
        try
        {
            var user = await _userRepository.GetUserById(id);
            if (user == null)
                return NotFound("Usuário não encontrado");
            return Ok(user);
        }
        catch (Exception e)
        {
            return StatusCode(500, $"Erro ao buscar usuário: {e.Message}");
        }
    }

    // GET /api/auth/check
    [HttpGet("check")]
    public IActionResult Check()
    {
        var token = Request.Cookies["ecobuilder_token"];

        if (string.IsNullOrWhiteSpace(token))
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = authHeader.Substring("Bearer ".Length).Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(token))
            return Unauthorized("Não autenticado");

        var session = _dbContext.Sessions
            .FirstOrDefault(s => s.Token == token && s.ExpiresAt > DateTime.UtcNow);

        if (session == null)
            return Unauthorized("Sessão expirada ou inválida");

        return Ok(new { userId = session.UserId });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        try
        {
            // 1) Tenta obter token do cookie
            var token = Request.Cookies["ecobuilder_token"];
    
            // 2) Fallback: Authorization: Bearer <token>
            if (string.IsNullOrWhiteSpace(token))
            {
                var authHeader = Request.Headers.Authorization.ToString();
                if (!string.IsNullOrWhiteSpace(authHeader) &&
                    authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    token = authHeader.Substring("Bearer ".Length).Trim();
                }
            }
    
            if (string.IsNullOrWhiteSpace(token))
            {
                return BadRequest("Token não encontrado");
            }
    
            // 3) Remove sessão ativa no banco
            var session = _dbContext.Sessions.FirstOrDefault(s => s.Token == token);
            if (session != null)
            {
                _dbContext.Sessions.Remove(session);
                await _dbContext.SaveChangesAsync();
            }
    
            // 4) Remove cookie no client
            Response.Cookies.Delete("ecobuilder_token", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict
            });
    
            return Ok("Logout realizado com sucesso");
        }
        catch (Exception e)
        {
            return StatusCode(500, $"Erro ao realizar logout: {e.Message}");
        }
    }

    
}