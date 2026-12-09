using DiscussionBoard.Data;
using DiscussionBoard.Data.Migrations;
using System.Data.Common;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


namespace DiscussionBoard.Services
{
    /// <summary>
    /// Class to allow database services/features for Posts.
    /// </summary>
    public class PostService : IPostService
    {
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// constructor to allow ApplicationDbContext to be injected.
        /// </summary>
        /// <param name="context">DbContext to inject</param>
        public PostService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Gets all not deleted threads and puts it in a list.
        /// </summary>
        public async Task<List<Post>> GetAllAsync()
        {
            try
            {
                return await _context.Posts
                    .Where(t => t.IsDeleted == false)
                    .Where(p => p.DiscussionThread.IsDeleted == false)
                    .Where(p => p.DiscussionThread.Forum.IsDeleted == false)
                    .OrderBy(t => t.Title)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Gets all deleted threads and puts it in a list.
        /// </summary>
        public async Task<List<Post>> GetAllDeletedAsync()
        {
            try
            {
                return await _context.Posts
                    .Where(p => p.IsDeleted == true)
                    .OrderBy(p => p.Title )
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
        /// <summary>
        /// Allows soft deletion of a post. Gives a deleted on and deleted by for it too.
        /// </summary>
        /// <param name="post">the post to be removed</param>
        public async Task RemoveAsync(Post post)
        {
            var update = await _context.Posts.FindAsync(post.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }
            update.IsDeleted = true;
            update.Title = post.Title;
            update.DeletedBy = post.DeletedBy;
            update.DeletedOn = post.DeletedOn;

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
        /// Allows a deleted post to be restored. Clears deleted on and deleted by for it too.
        /// </summary>
        /// <param name="post">the post to be restored</param>
        public async Task RestoreAsync(Post post)
        {
            var update = await _context.Posts.FindAsync(post.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }
            update.IsDeleted = false;
            update.Title = post.Title;
            update.DeletedBy = post.DeletedBy;
            update.DeletedOn = post.DeletedOn;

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
        /// Allows all deleted posts to be restored. Clears deleted on and deleted by for it too. Admin only.
        /// </summary>
        public async Task RestoreAllAsync()
        {
            var deletedPosts = await _context.Posts
                .Where(f => f.IsDeleted == true)
                .ToListAsync();

            foreach (var posts in deletedPosts)
            {
                posts.IsDeleted = false;
                posts.Title = posts.Title;
                posts.DeletedBy = string.Empty;
                posts.DeletedOn = null;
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
        /// Gets a list of posts based on its thread id.
        /// </summary>
        /// <param name="threadId">id of a post's threadId</param>
        public async Task<List<Post>> GetForThreadAsync(int threadId)
        {
            try
            {
                return await _context.Posts
                    .Where(p => p.DiscussionThreadId == threadId)
                    .Where(p => p.IsDeleted == false)
                    .OrderBy(p => p.Title)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Gets a thread on a post's threadId. Allows a page to
        /// use stuff from a user without having to inject another service to that page.
        /// </summary>
        /// <param name="id">id of a post's threadId</param>
        public async Task<DiscussionThread?> GetPostThreadAsync(int id)
        {
            DiscussionThread? author;
            try
            {
                author = await _context.DiscussionThreads.FindAsync(id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            return author;
        }

        ///<summary>Gets a forum on a post's thread's forumId. Allows a page to
        /// use stuff from a forum without having to inject another service to that page.</summary>
       /// <param name="id">id of a post thread's forumId</param>
        public async Task<Forum?> GetPostForumAsync(int id)
        {
            Forum? forum;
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

        /// <summary>
        /// Allows the posts from the post tree partial page to access user info like display name, username,
        /// and avatar.
        /// </summary>
        public async Task<List<Post>> GetForAuthorsAsync()
        {
            var authors = new List<Post>();
            try
            {
                authors = await _context.Posts
                    .Include(p => p.ApplicationUser)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            return authors;
        }

        /// <summary>
        ///Adds a post. When used for Page Models, only Content should be allowed to be named by
        /// a user. The rest should be generated behind the scenes.
        /// </summary>
        /// <param name="post">the new post to be added to the database</param>
        public async Task<Post> AddAsync(Post post)
        {
            try
            {
                _context.Posts.Add(post);
                await _context.SaveChangesAsync();
                return post;
            }
            catch (DbException e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        /// <summary>
        /// Updates a post. Only Content should be allowed to be edited by
        /// a user. The rest should be generated behind the scenes.
        /// </summary>
        ///  <param name="post">the post to be changed</param>
        public async Task UpdateAsync(Post post)
        {
            var update = await _context.Posts.FindAsync(post.Id);
            if (update == null)
            {
                throw new KeyNotFoundException();
            }

            update.Title = post.Title;
            update.Content = post.Content;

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
        /// Gets 1 post based on its id.
        /// </summary>
        ///  <param name="id">the post to be gotten</param>
        public async Task<Post?> GetAsync(int id)
        {
            try
            {
                return await _context.Posts
                    .FindAsync(id);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}
