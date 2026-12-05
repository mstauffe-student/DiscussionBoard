using Microsoft.AspNetCore.Identity;
using DiscussionBoard.Services;

namespace DiscussionBoard.Models
{
    /**
     * Class that represents the users of this discussion board.
     */
    public class ApplicationUser : IdentityUser
    {
        public ICollection<Forum> Forums { get; set; } = new List<Forum>();
        public ICollection<DiscussionThread> DiscussionThreads { get; set; } = new List<DiscussionThread>();
        //Many to 1 for DiscussionThreads^^
        public ICollection<Post> Posts { get; set; } = new List<Post>(); //Many to 1 for Posts

        public string DisplayName { get; set; } = string.Empty;

        public string AvatarId { get; set; } = "default";
    }
}
