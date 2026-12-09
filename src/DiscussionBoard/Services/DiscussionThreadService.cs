using System.Data.Common;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services

{
    /// <summary>
    ///Class to allow database services/features for Discussion threads.
    /// </summary>
    public class DiscussionThreadService : IDiscussionThreadService
    {
        private readonly ApplicationDbContext _context;

        /// <summary>
        ///constructor to allow ApplicationDbContext to be injected.
        /// </summary>
        /// <param name="context">DbContext to inject</param>
        public DiscussionThreadService(ApplicationDbContext context)
        {
            _context = context;
            //_logger = logger;
        }

        /// <summary>
        /// Gives a list of all non-deleted threads.
        /// </summary>
        public async Task<List<DiscussionThread>> GetAllAsync()
        {
            try
            {
                return await _context.DiscussionThreads
                    .Where(t => t.IsDeleted == false)
                    .Where(p => p.Forum.IsDeleted == false)
                    .OrderBy(t => t.Title )
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

         /// <summary>
        /// Gives a list of all deleted threads.
        /// </summary>
        public async Task<List<DiscussionThread>> GetAllDeletedAsync()
        {
            try
            {
                return await _context.DiscussionThreads
                    .Where(t => t.IsDeleted == true)
                    .OrderBy(t => t.Title )
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Gets 1 thread based on its id.
        /// </summary>
        ///<param name="id">id of a thread</param>
        public async Task<DiscussionThread?> GetAsync(int id)
        {
            try
            {
                return await _context.DiscussionThreads
                    .FindAsync(id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Gets a list of threads based on its forum id.
        /// </summary>
        /// <param name="forumId">id of a thread's forumId</param>
        public async Task<List<DiscussionThread>> GetForForumAsync(int forumId)
        {
            try
            {
                return await _context.DiscussionThreads
                    .Where(dt => dt.ForumId == forumId)
                    .OrderBy(dt => dt.Title)
                    .Where(dt => dt.IsDeleted == false)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Adds a threads. When used for Page Models, only Content and Title should be allowed to be named by
        /// a user. The rest should be generated behind the scenes.
        /// </summary>
        ///<param name="thread">the new thread to be added to the database</param>
        public async Task<DiscussionThread> AddAsync(DiscussionThread thread)
        {
            try
            {
                 _context.DiscussionThreads.Add(thread);
                await _context.SaveChangesAsync();
                return thread;
            }
            catch (DbException e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Updates a thread. Only Content and Title should be allowed to be edited by
        /// a user. The rest should be generated behind the scenes.
        /// </summary>
        /// <param name="thread">the thread to be changed</param>
        public async Task UpdateAsync(DiscussionThread thread)
        {
            var update = await _context.DiscussionThreads.FindAsync(thread.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }
            update.Title =  thread.Title;
            update.Content =  thread.Content;
            update.Posts = thread.Posts;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Allows soft deletion of a thread. Gives a deleted on and deleted by for it too.
        /// </summary>
        /// <param name="thread">the thread to be removed</param>
        public async Task RemoveAsync(DiscussionThread thread)
        {
            var update = await _context.DiscussionThreads.FindAsync(thread.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }
            update.IsDeleted = true;
            update.Title = thread.Title;
            update.DeletedBy = thread.DeletedBy;
            update.DeletedOn = thread.DeletedOn;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Allows a deleted thread to be restored. Clears deleted on and deleted by for it too.
        /// </summary>
        /// <param name="thread">the thread to be restored</param>
        public async Task RestoreAsync(DiscussionThread thread)
        {
            var update = await _context.DiscussionThreads.FindAsync(thread.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }
            update.IsDeleted = false;
            update.Title = thread.Title;
            update.DeletedBy = thread.DeletedBy;
            update.DeletedOn = thread.DeletedOn;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Allows all deleted threads to be restored. Clears deleted on and deleted by for it too.
        /// </summary>
        public async Task RestoreAllAsync()
        {
            var deletedThreads = await _context.DiscussionThreads
                .Where(f => f.IsDeleted == true)
                .ToListAsync();

            foreach (var deletedThread in deletedThreads)
            {
                deletedThread.IsDeleted = false;
                deletedThread.Title = deletedThread.Title;
                deletedThread.DeletedBy = string.Empty;
                deletedThread.DeletedOn = null;
            }
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Allows a page to access user info like display name and avatar from a thread.
        /// </summary>
        public async Task<List<DiscussionThread>> GetForAuthorsAsync()
        {
            var threads = new List<DiscussionThread>();
            try
            {
                threads = await _context.DiscussionThreads
                    .Include(d => d.ApplicationUser)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            return threads;
        }

        ///<summary>Gets a forum on a thread's forumId. It a page to
        /// use stuff from a forum without having to inject another service to that page.
        /// </summary>
        /// <param name="id">id of a thread's forumId</param>
        public async Task<Forum> GetThreadForumAsync(int id)
        {
            Forum forum;
            try
            {
                forum = await _context.Forums.FindAsync(id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            return forum;
        }
    }
}
