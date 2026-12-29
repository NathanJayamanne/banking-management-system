using BankApi.Models;

namespace BankApi.Services
{
    public interface IUserService
    {
        Task<UserDto> CreateAsync(UserCreateDto dto, CancellationToken ct = default);
        Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<UserDto?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<UserDto?> GetByUsernameAsync(string name, CancellationToken ct = default);
        Task<IReadOnlyList<UserDto>> ListAsync(int page = 1, int pageSize = 50, CancellationToken ct = default);
        Task UpdateAsync(int id, UserUpdateDto dto, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);

        Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct = default);
    }
}
