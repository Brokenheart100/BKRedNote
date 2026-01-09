namespace BKRedNote.Service.Identity.Models;
public record RegisterRequest(string Mobile, string Password);
public record LoginRequest(string Mobile, string Password);
public record AuthResponse(string AccessToken, string RefreshToken, long ExpiresIn);