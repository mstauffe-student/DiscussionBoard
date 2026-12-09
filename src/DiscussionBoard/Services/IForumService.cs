using DiscussionBoard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services
{
    /// <summary>
    /// Class to allow injection for ForumService.
    /// </summary>
    public interface IForumService
    {
      Task<List<Forum>> GetAllAsync();
      Task<Forum?> GetAsync(int id);
      Task<Forum> AddAsync(Forum forum);
      Task UpdateAsync(Forum forum);
      Task<List<Forum>> GetForAuthorsAsync();
      Task RemoveAsync(Forum forum);
      Task RestoreAsync(Forum forum);
      Task<List<Forum>> GetAllDeletedAsync();
      Task RestoreAllAsync();
    }
}
