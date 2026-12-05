using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;


namespace DiscussionBoard.Services
{
    /**
     * Class to allow database services/features for Forums.
     */
    public class ForumService : IForumService
    {
        private readonly ApplicationDbContext _context;

        /**
         * constructor to allow ApplicationDbContext and ILogger to be injected.
         * <param name="context">DbContext to inject</param>
         * <param name="logger">logger to inject</param>
         */
        public ForumService(ApplicationDbContext context)
        {
            _context = context;
        }

        /**
         * Gives a list of all Forums that aren't deleted.
         */
        public async Task<List<Forum>> GetAllAsync()
        {
            try
            {
                return await _context.Forums
                    .Where(f => f.IsDeleted == false)
                    .OrderBy(f => f.Name)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

        }

        /**
         * Gets 1 forum based on its id.
         * <param name="id">id of a forum</param>
         */
        public async Task<Forum?> GetAsync(int id)
        {
            try
            {
                return await _context.Forums
                    .FindAsync(id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                // _logger.LogError($"Couldn't get DiscussionThread with id {id}, {e.Message}");
                throw;
            }
        }

        /**
         * Adds a forum. When used for Page Models, only Description and Name should be allowed to be named by
         * a user. The rest should be generated behind the scenes.
         * <param name="forum">the new forum to be added to the database</param>
         */
        public async Task<Forum> AddAsync(Forum forum)
        {
            try
            {
                _context.Forums.Add(forum);
                await _context.SaveChangesAsync();
                return forum;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                // _logger.LogError($"Couldn't add DiscussionThread {thread}, {e.Message}");
                throw;
            }

        }

        /**
        * Updates a forum. Only Description and Name should be allowed to be edited by
        * a user. The rest should be generated behind the scenes.
        * <param name="forum">the forum to be changed</param>
        */
        public async Task UpdateAsync(Forum forum)
        {
            var update = await _context.Forums.FindAsync(forum.Id);
            if (update == null)
            {
                // _logger.LogError("Couldn't find that thread");
                throw new KeyNotFoundException();
            }
            update.Name =  forum.Name;
            update.Description =  forum.Description;
            update.DiscussionThreads = forum.DiscussionThreads;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                // _logger.LogError($"Couldn't update DiscussionThread {thread}, {e.Message}");
                throw;
            }
        }

        /**
         * Allows the Forums Index page to access user info like display name and avatar.
         */
        public async Task<List<Forum>> GetForAuthorsAsync()
        {
            var forums = new List<Forum>();
            try
            {
                forums = await _context.Forums
                    .Include(d => d.ApplicationUser)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                // _logger.LogError($"Couldn't get Post with id {threadId}, {e.Message}");
                throw;
            }
            return forums;
        }
    }
}
