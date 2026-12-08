using Microsoft.EntityFrameworkCore;
using Npgsql;
using MiniNetflix.Identity.Data;
using MiniNetflix.Identity.Data.Models;
using MiniNetflix.Identity.Repositories.Interfaces;
using MiniNetflix.Identity.Errors;

namespace MiniNetflix.Identity.Repositories.Impl
{
    /// <inheritdoc />
    public class UserProfileRepository : IUserProfileRepository
    {
        private readonly ApplicationDbContext _context;

        public UserProfileRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public Task<UserProfile?> GetByUserIdAsync(int userId)
        {
            return _context.UserProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        /// <inheritdoc />
        public async Task<UserProfile> CreateAsync(UserProfile profile)
        {
            _context.UserProfiles.Add(profile);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_UserProfiles_UserId" })
            {
                _context.Entry(profile).State = EntityState.Detached;
                throw new ConflictException("profile_already_exists", "Профиль пользователя уже существует.");
            }

            return profile;
        }

        /// <inheritdoc />
        public async Task<UserProfile> UpdateAsync(UserProfile profile)
        {
            _context.Entry(profile).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return profile;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteByUserIdAsync(int userId)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
            {
                return false;
            }

            _context.UserProfiles.Remove(profile);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}

