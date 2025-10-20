using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Data;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public class UserRepository : BaseRepository<User>, IUserRepository
    {
        public UserRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<User> GetByEmailAsync(string email)
        {
            return await _dbSet
                .FirstOrDefaultAsync(u => u.Email == email.ToLower());
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _dbSet
                .AnyAsync(u => u.Email == email.ToLower());
        }

        public async Task<IEnumerable<User>> GetUsersByRoleAsync(UserRole role)
        {
            return await _dbSet
                .Where(u => u.Role == role)
                .OrderBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetActiveCustomersAsync()
        {
            return await _dbSet
                .Where(u => u.Role == UserRole.Customer)
                .OrderBy(u => u.CreatedDate)
                .ToListAsync();
        }

        public async Task<int> GetUserCountByRoleAsync(UserRole role)
        {
            return await _dbSet
                .CountAsync(u => u.Role == role);
        }

        public override async Task<User> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(u => u.Bookings)
                .ThenInclude(b => b.Event)
                .FirstOrDefaultAsync(u => u.Id == id);
        }
    }
}