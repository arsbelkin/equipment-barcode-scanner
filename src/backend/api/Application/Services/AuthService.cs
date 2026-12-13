using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Auth;
using EquipmentScanner.Application.TransferModels.User;
using EquipmentScanner.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EquipmentScanner.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtOptions> jwtOptions)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<LoginResponseDTO> RegisterUserAsync(
        UserRegisterDTO dto, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(dto.Email);
        if (await _userRepository.CheckUserByEmailAsync(normalizedEmail, cancellationToken))
            throw new ExistedEmailException();
        
        if (dto.Password != dto.Password2)
            throw new NotValidUserException();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            CreatedTime = DateTime.UtcNow,
            IsAdmin = false
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        await _userRepository.CreateUserAsync(user, cancellationToken);

        var response = GenerateJWTToken(user);
        return response;
    }

    public async Task<LoginResponseDTO> LoginAsync(
        UserLoginDTO dto, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(dto.Email);
        var user = await _userRepository.GetUserByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
            throw new LoginException();

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verification == PasswordVerificationResult.Failed)
            throw new LoginException();

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            await _userRepository.UpdatePasswordHashAsync(user, cancellationToken);
        }

        var response = GenerateJWTToken(user);
        return response;
    }

    public async Task<UserInfoDTO> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user is null)
            throw new NotValidUserException();

        var userInfo = CreateUserInfoDTO(user);
        return userInfo;
    }

    private LoginResponseDTO GenerateJWTToken(User user)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_jwtOptions.AccessTokenMinutes);
        var role = "User";
        if (user.IsAdmin)
            role = "Admin";

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_jwtOptions.SigningKey);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("role", role)
            }),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var response = new LoginResponseDTO
        {
            AccessToken = tokenHandler.WriteToken(token),
            ExpiresAtUtc = expiresAt,
            User = CreateUserInfoDTO(user),
            TokenType = "Bearer"
        };

        return response;
    }

    private static UserInfoDTO CreateUserInfoDTO(User user)
    {
        var userInfo = new UserInfoDTO
        {
            Id = user.Id,
            Email = user.Email,
            CreatedTime = user.CreatedTime,
            IsAdmin = user.IsAdmin
        };

        return userInfo;
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
