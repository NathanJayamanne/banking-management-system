using System.Security.Cryptography;
using BankApi.Data;
using BankApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Services
{
    public sealed class UserService : IUserService
    {
        private readonly AppDbContext _db;
        public UserService(AppDbContext db) => _db = db;

        public async Task<UserDto> CreateAsync(UserCreateDto dto, CancellationToken ct = default)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(u => u.Email == email, ct))
                throw new InvalidOperationException($"Email '{dto.Email}' already exists.");

            var user = new User
            {
                Name = dto.Name.Trim(),
                Email = email,
                Address = dto.Address,
                Phone = dto.Phone,
                Picture = dto.Picture,
                PasswordHash = HashPassword(dto.Password)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            return new UserDto(user.Id, user.Name, user.Email, user.Address, user.Phone, user.Picture);
        }

        public Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
            _db.Users.AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Address, u.Phone, u.Picture))
                .SingleOrDefaultAsync(ct);

        public Task<UserDto?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            var e = email.Trim().ToLowerInvariant();
            return _db.Users.AsNoTracking()
                .Where(u => u.Email == e)
                .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Address, u.Phone, u.Picture))
                .SingleOrDefaultAsync(ct);
        }

        public Task<UserDto?> GetByUsernameAsync(string name, CancellationToken ct = default) =>
            _db.Users.AsNoTracking()
                .Where(u => u.Name == name)
                .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Address, u.Phone, u.Picture))
                .SingleOrDefaultAsync(ct);

        public async Task<IReadOnlyList<UserDto>> ListAsync(int page = 1, int pageSize = 50, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 200);

            return await _db.Users.AsNoTracking()
                .OrderBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Address, u.Phone, u.Picture))
                .ToListAsync(ct);
        }

        public async Task UpdateAsync(int id, UserUpdateDto dto, CancellationToken ct = default)
        {
            var user = await _db.Users.FindAsync(new object?[] { id }, ct)
                ?? throw new KeyNotFoundException($"User id '{id}' not found.");

            user.Name = dto.Name;
            if (!string.IsNullOrWhiteSpace(dto.Email))
                user.Email = dto.Email.Trim().ToLowerInvariant();
            user.Address = dto.Address;
            user.Phone = dto.Phone;
            user.Picture = dto.Picture;

            if (!string.IsNullOrWhiteSpace(dto.NewPassword))
                user.PasswordHash = HashPassword(dto.NewPassword);

            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                ?? throw new KeyNotFoundException($"User id '{id}' not found.");

            var accountCount = await _db.Accounts.AsNoTracking().CountAsync(a => a.UserId == id, ct);
            if (accountCount > 0)
                throw new InvalidOperationException("User has linked accounts; close/transfer them first.");

            _db.Users.Remove(user);
            await _db.SaveChangesAsync(ct);
        }

        private static string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[16];
            rng.GetBytes(salt);

            const int iterations = 100_000;
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);
            return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }


        public async Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct = default)
        {
            var user = await _db.Users.FindAsync(new object[] { id }, ct)
                ?? throw new KeyNotFoundException($"User id '{id}' not found.");

            user.PasswordHash = HashPassword(newPassword);
            await _db.SaveChangesAsync(ct);
        }



    }
}
