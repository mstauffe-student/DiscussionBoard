namespace DiscussionBoard.Models
{
    /// <summary>
    /// Helper for Users page
    /// </summary>
    public class UserModelHelper
    {
        public bool IsAdmin { get; set; }
        public string SelectedUserId { get; set; }
        public ApplicationUser ChosenUser { get; set; }
    }
}
