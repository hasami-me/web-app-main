using BCrypt.Net;
using MaintenanceWebApi.Configuration;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.DTOs.Auth;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;

namespace MaintenanceWebApi.Services;

/// <summary>
/// Service for handling authentication operations
/// </summary>
public class AuthService
{
    private readonly ApplicationDbContext _context;
    private readonly AppSettings _appSettings;
    private readonly ILogger<AuthService> _logger;
    private readonly ITenantContext _tenantContext;

    public AuthService(
        ApplicationDbContext context,
        IOptions<AppSettings> appSettings,
        ILogger<AuthService> logger, ITenantContext tenantContext)
    {
        _context = context;
        _appSettings = appSettings.Value;
        _logger = logger;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            // Check if email already exists
            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Email address is already registered"
                };
            }

            // Create new user
            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRole.User,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsActive = true,
                TenantId = _tenantContext.TenantId

            };

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("New user registered: {Email}", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Registration successful",
                User = MapToUserResponse(user)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user registration");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred during registration"
            };
        }
    }

    /// <summary>
    /// Authenticate user with email and password
    /// </summary>
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            // Check if user is locked out
            if (user.IsLockedOut())
            {
                var remainingTime = user.LockoutEnd.Value - DateTime.UtcNow;
                return new AuthResponse
                {
                    Success = false,
                    Message = $"Account is locked out. Please try again in {remainingTime.Minutes} minutes."
                };
            }

            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                user.LockOut(TimeSpan.FromMinutes(15));
                user.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogWarning("Failed login attempt for user: {Email}", user.Email);

                return new AuthResponse
                {
                    Success = false,
                    Message = "Invalid email or password"
                };
            }

            // Check if user is active
            if (!user.IsActive)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Account is deactivated. Please contact administrator."
                };
            }

            // Update last login
            user.LastLoginAt = DateTime.UtcNow;
            user.ResetLockout();
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User logged in successfully: {Email}", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful",
                User = MapToUserResponse(user)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred during login"
            };
        }
    }

    /// <summary>
    /// Get user by ID
    /// </summary>
    public async Task<User?> GetUserByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    /// <summary>
    /// Get user by email
    /// </summary>
    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    /// <summary>
    /// Update user profile
    /// </summary>
    public async Task<AuthResponse> UpdateProfileAsync(int userId, UpdateProfileRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            user.FullName = request.FullName;
            user.PhoneNumber = request.PhoneNumber;
            user.Address = request.Address;
            user.UpdatedAt = DateTime.UtcNow;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return new AuthResponse
            {
                Success = true,
                Message = "Profile updated successfully",
                User = MapToUserResponse(user)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating profile");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred while updating profile"
            };
        }
    }

    /// <summary>
    /// Change user password
    /// </summary>
    public async Task<AuthResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Verify current password
            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "Current password is incorrect"
                };
            }

            // Update password
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Password changed for user: {Email}", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Password changed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password");
            return new AuthResponse
            {
                Success = false,
                Message = "An error occurred while changing password"
            };
        }
    }

    /// <summary>
    /// Create admin user if not exists
    /// </summary>
    public async Task CreateAdminUserIfNotExists()
    {
        try
        {
            var adminExists = await _context.Users.AnyAsync(u => u.Role == UserRole.Admin);
            if (!adminExists)
            {
                var admin = new User
                {
                    FullName = "System Administrator",
                    Email = "admin@maintenance.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = UserRole.Admin,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsActive = true,
                    TenantId = _tenantContext.TenantId

                };

                await _context.Users.AddAsync(admin);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Default admin user created");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating admin user");
        }
    }

    /// <summary>
    /// Check if user is admin
    /// </summary>
    public bool IsAdmin(User user)
    {
        return user.Role == UserRole.Admin;
    }

    /// <summary>
    /// Map User entity to UserResponse DTO
    /// </summary>
    private UserResponse MapToUserResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address,
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt,
            IsActive = user.IsActive

        };
    }
}

