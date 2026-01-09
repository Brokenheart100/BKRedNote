using BKRedNote.Service.Identity.Models;
using BKRedNote.Service.Identity.Services;
using BKRedNote.Shared.Models;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace BKRedNote.Service.Identity.Controllers;

[ApiController]
[Route("api/auth")] // 确保这里是 api/auth
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<Result<AuthResponse>> Login([FromBody] LoginRequest req) // 必须加 FromBody
    {
        return await _authService.LoginAsync(req);
    }

    [HttpPost("register")]
    public async Task<Result<long>> Register([FromBody] RegisterRequest req)
    {
        return await _authService.RegisterAsync(req);
    }
}