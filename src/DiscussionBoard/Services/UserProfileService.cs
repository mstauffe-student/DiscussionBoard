using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services
{
    public class UserProfileService : IUserProfileService
    {

        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Constructor to allow ApplicationDbContext to be injected.
        /// </summary>
        /// <param name="context">DbContext to inject</param>
        public UserProfileService(ApplicationDbContext context)
        {
            _context = context;
            // _logger = logger;
        }

        /// <summary>
        /// Gets users and puts it in a list.
        /// </summary>
        public async Task<List<ApplicationUser>> GetAllAsync()
        {
            try
            {
                return await _context.Users
                    .OrderBy(au => au.UserName )
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Checks if a display name is taken or not.
        /// </summary>
        /// <param name="displayName">potential name of a user</param>
        /// <param name="excludeUserId">id of same user</param>
        public async Task<bool> IsDisplayNameAvailableAsync(string displayName, string?
            excludeUserId = null)
        {
            displayName.Trim();
            if (displayName.Length < 2 || displayName.Length > 60)
            {
                return false;
            }

            return !await _context.Users.AnyAsync(au => au.DisplayName.ToLower().Trim().Equals(displayName.ToLower().Trim())
            && au.Id != excludeUserId);
        }

    }
}
