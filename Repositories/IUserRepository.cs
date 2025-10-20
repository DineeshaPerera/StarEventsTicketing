using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User> GetByEmailAsync(string email);
        Task<bool> EmailExistsAsync(string email);
        Task<IEnumerable<User>> GetUsersByRoleAsync(UserRole role);
        Task<IEnumerable<User>> GetActiveCustomersAsync();
        Task<int> GetUserCountByRoleAsync(UserRole role);
    }
}