using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.Pages.Forums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums
{
    [Authorize]
    [ValidateAntiForgeryToken]
    public class ForumCreate : PageModel
    {
        [BindProperty]
        public UserForumInput Input { get; set; } = new();
        private readonly IDiscussionThreadService _threads;
        private readonly IForumService _forums;
        private readonly ILogger<ForumCreate> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        public ApplicationUser? CurrentUser;


        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="threads">Service to manage threads</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">Service to manage users</param>
        /// <param name="forums">Service to manage forums</param>
        public ForumCreate(IDiscussionThreadService threads, ILogger<ForumCreate> logger, UserManager<ApplicationUser> userManager,
            IForumService forums)
        {
            _threads = threads;
            _logger = logger;
            _userManager = userManager;
            _forums = forums;
        }

        /// <summary>
        /// Allows a user to add a thread to a forum. Users can only add title and content.
        /// </summary>
        /// <param name="forumId">id of the thread</param>
        /// <param name="name">thread title to be added</param>
        /// <param name="description">thread content to be added</param>
        public async Task<IActionResult> OnPostAsync(int forumId, string name, string description)
        {
            Forum? forumLog = null; //for logging
            try
            {
                forumLog = await _forums.GetAsync(forumId); //For logging
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load forum for logging.");
                throw;
            }

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a post.
                TempData["ErrorMessage"] = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to create a forum!");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            if (string.IsNullOrEmpty(description))
            {
                //Makes sure content is not null.
                description = "";
            }
            if (string.IsNullOrEmpty(name))
            {
                //Makes sure the title has a name.
                TempData["ErrorMessage"] = "Name and description can't be empty or less than 2 characters.";
                _logger.LogWarning("User '{User}' tried to create forum name '{name}' that's empty or less than 2 characters.",
                    CurrentUser.DisplayName, name);
                return RedirectToPage();
            }

            string? user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user == null)
            {
                //Stops an unauthorized user from making a post.
                TempData["ErrorMessage"] = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to create a forum!");
                return RedirectToPage();
            }
            else
            {
                Input.Name  = name;
                Input.Description = description;
                Forum forum = new Forum()
                {
                    Name = Input.Name,
                    Description = Input.Description,
                    CreatedAt =  DateTimeOffset.UtcNow,
                    ApplicationUserId = user,
                    IsDeleted = false
                };
                try
                {
                    await _forums.AddAsync(forum);
                }
                catch (Exception e)
                {
                    //Hopefully catches if there's a database issue
                    Console.WriteLine(e.Message);
                    TempData["ErrorMessage"] = "Something went wrong. Couldn't add this forum. " + e.Message;
                    _logger.LogError("Could not add thread! User '{User}' failed to add forum with name '{Name}' and content '{Desc}'. {ErrorMessage}"
                        ,CurrentUser.DisplayName, name, description, e.Message);
                    return RedirectToPage();
                }

                TempData["Message"] = "You have successfully created a forum!";
                _logger.LogInformation("User '{User}' created forum with name '{name}' and content '{Desc}'.",
                    CurrentUser.DisplayName, name, description);
            }
            return RedirectToPage();
        }
    }
}
