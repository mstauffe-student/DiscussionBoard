using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace DiscussionBoard.Models
{
    /**
     * Represents a forum for a discussion board.
     */
    public class Forum : EntityBase
    {
        [MaxLength(50, ErrorMessage = "Name cannot be longer than 50 characters.")]
        [MinLength(2, ErrorMessage = "Name cannot be smaller than 2 characters.")]
        public required string Name { get; set; } = null!; //required name
        public string? Description { get; set; } //optional info

        public ICollection<DiscussionThread> DiscussionThreads { get; set; } = new List<DiscussionThread>();
        //Many to 1 with DiscussionThread^^^

        public DateTimeOffset? CreatedAt { get; set; } //date it was made
        public string? ApplicationUserId { get; set; } //Foreign key for Application Users
        public ApplicationUser? ApplicationUser { get; set; } = null!; //1 to Many Application Users
        public string? DeletedBy { get; set; } = null;
        public DateTimeOffset? DeletedOn { get; set; } = null;
    }
}
