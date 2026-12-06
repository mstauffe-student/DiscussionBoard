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
            TempData["ErrorMessage"] = "Sorry, but something went wrong." + e.Message;
            _logger.LogError("Items failure in Forum/Index: {error}", e.Message);
            throw;
        }
        if (Items == null || Items.Count == 0)
        {
            ViewData["IfEmpty"] = "No forums have been made.";
        }
        return Page();
    }
}
