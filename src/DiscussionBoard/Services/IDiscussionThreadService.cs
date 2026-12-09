using DiscussionBoard.Models;

namespace DiscussionBoard.Services
{
    /// <summary>
    /// Interface for DiscussionThreadService for dependency injection.
    /// </summary>
    public interface IDiscussionThreadService
    {
        Task<DiscussionThread?> GetAsync(int id);
        Task<List<DiscussionThread>> GetForForumAsync(int forumId);
        Task<DiscussionThread> AddAsync(DiscussionThread thread);
        Task UpdateAsync(DiscussionThread thread);
        Task<List<DiscussionThread>> GetAllAsync();
        Task<List<DiscussionThread>> GetForAuthorsAsync();
        Task<Forum> GetThreadForumAsync(int id);
        Task RemoveAsync(DiscussionThread thread);
        Task RestoreAsync(DiscussionThread thread);
        Task<List<DiscussionThread>> GetAllDeletedAsync();
        Task RestoreAllAsync();

    }
}
