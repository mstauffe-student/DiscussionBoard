using System.ComponentModel.DataAnnotations;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Mvc;

namespace DiscussionBoard.Pages.Forums
{
    /// <summary>
    /// Helper for forum inputs
    /// </summary>
    public class UserForumInput
    {
        [MaxLength(160, ErrorMessage = "Name cannot exceed 160 characters")]
        [MinLength(2, ErrorMessage = "Name cannot be smaller than 2 characters")]
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; } = string.Empty;
        public int? DiscussionThreadId { get; set; }
    }
}
