using DiscussionBoard.Models;

namespace DiscussionBoard.Services
{
    /// <summary>
    /// Interface for PostService for dependency injection.
    /// </summary>
    public interface IPostService
    {
        Task<List<Post>> GetForThreadAsync(int threadId);
        Task<Post> AddAsync(Post post);
        Task<List<Post>> GetForAuthorsAsync();
        Task<DiscussionThread?> GetPostThreadAsync(int id);
        Task UpdateAsync(Post post);
        Task<Post?> GetAsync(int id);
        Task<Forum?> GetPostForumAsync(int id);
        Task RemoveAsync(Post post);
        Task RestoreAsync(Post post);
        Task<List<Post>> GetAllDeletedAsync();
        Task RestoreAllAsync();
        Task<List<Post>> GetAllAsync();
    }
}
