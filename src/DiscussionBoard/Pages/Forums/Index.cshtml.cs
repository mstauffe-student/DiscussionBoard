using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DiscussionBoard.Authorization;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace DiscussionBoard.Pages.Forums;

[Authorize]
public class ForumsModel : PageModel
{
    private readonly ILogger<ForumsModel> _logger;
    private readonly IForumService _forums;
    private readonly UserManager<ApplicationUser> _userManager;

    public List<Forum> Items { get; private set; } = new();
    public List<Forum> Authors = new();
    public ApplicationUser? CurrentUser;
    public Boolean UserIsAdmin = false;

    [TempData]
    public string ErrorMessage {get; set;} = string.Empty;
    [TempData]
    public string Message {get; set;} = string.Empty;

    /// <summary>
    /// The Forums page, displaying all active forums
    /// </summary>
    /// <param name="forums">Service to manage forums</param>
    /// <param name="logger">Logging provider</param>
    /// <param name="userManager">User provider</param>
    public ForumsModel(IForumService forums, ILogger<ForumsModel> logger, UserManager<ApplicationUser> userManager)
    {
        _forums = forums;
        _logger = logger;
        _userManager = userManager;
    }

    /// <summary>
    /// Returns a list of the active forums on the site
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        CurrentUser = await _userManager.GetUserAsync(User);
        if (CurrentUser == null) //Sets up for logging
        {
            //Stops an unauthorized user from making a post.
            return RedirectToPage();
        }
        UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
        try
        {
            Authors = await _forums.GetForAuthorsAsync();
            Items = await _forums.GetAllAsync();
        }
        catch (Exception e)
        {
            ErrorMessage = "Sorry, but something went wrong." + e.Message;
            _logger.LogError("Items failure in Forum/Index: {error}", e.Message);
            throw;
        }
        if (Items == null || Items.Count == 0)
        {
            ViewData["IfEmpty"] = "No forums have been made.";
        }
        return Page();
    }

        /// <summary>
        /// Allows a user to remove a forum.
        /// </summary>
        ///<param name="forumId">id of the forum</param>
        public async Task<IActionResult> OnPostDeleteForumAsync(int forumId)
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a post.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to remove a forum!");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Forum? forum = await _forums.GetAsync(forumId);

            Forum deleteForum = new Forum
            {
                Name = forum.Name,
                DeletedBy = CurrentUser.DisplayName,
                DeletedOn = DateTimeOffset.UtcNow,
                Id = forum.Id,
            };
            try
            {
               await _forums.RemoveAsync(deleteForum);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't edit this. " + e.Message;
                _logger.LogError("Could not remove thread! User '{User}' failed to remove '{forum}': {ErrorMessage}"
                    , CurrentUser.DisplayName, forum.Name, e.Message);
                return RedirectToPage();
            }
            Message = $"You deleted thread: {forum.Name}.";
            _logger.LogInformation("User '{User}' successfully removed '{thread}'."
                , CurrentUser.DisplayName, forum.Name);
            return RedirectToPage();
        }

}
