using System.Security.Claims;
using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums
{
    [Authorize]
    [ValidateAntiForgeryToken]
    public class ForumEdit : PageModel
    {
        private readonly IForumService _forums;
        private readonly ILogger<ForumEdit> _logger;
        private readonly IApplicationAuthorizationService _auth;
        [BindProperty]
        public UserForumInput Input { get; set; } = new();

        public Forum? Forum;

        private readonly UserManager<ApplicationUser> _userManager;
        public ApplicationUser? CurrentUser;
        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;

        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="forums">Service to manage forums</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">Service to manage users</param>
        /// <param name="auth">Service to manage authorization</param>
        public ForumEdit(IForumService forums, ILogger<ForumEdit> logger, IApplicationAuthorizationService auth,
            UserManager<ApplicationUser> userManager)
        {
            _forums = forums;
            _logger = logger;
            _auth = auth;
            _userManager = userManager;
        }

        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="forumId">id of the forum</param>
        public async Task<IActionResult> OnGetAsync(int forumId)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage);
                string errorList = string.Join(", ", errors);

                ErrorMessage = $"Something went wrong: {errorList}";
                return RedirectToPage();
            }

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a forum.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to edit a forum!");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Forum = null;
            try
            {
                Forum = await _forums.GetAsync(forumId); //Loads thread to be edited
                if (Forum == null)
                {
                    _logger.LogWarning("User '{User}' tried to edit a forum but the forum was not valid!",
                        CurrentUser.DisplayName);
                    return NotFound();
                }
                if(Forum.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to edit deleted forum '{forum}'!"
                        , CurrentUser.DisplayName, Forum?.Name);
                    TempData["EditThreadError"] = "That thread is deleted.";
                    return NotFound();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            var user = User; //Makes sure the active user is valid
            if (user == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a forum '{forum}'!",
                    Forum.Name);
                return Forbid();
            }

            var isAuthorized = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //Makes sure the active user is an admin
            if (!isAuthorized)
            {
                ErrorMessage = "You are not authorized to edit that thread.";
                _logger.LogWarning("User '{User}' tried to edit a thread but is not authorized to edit that forum '{forum}'!",
                     CurrentUser.DisplayName, Forum.Name);
                return Forbid();
            }

            return Page();
        }

        /// <summary>
        /// Takes a threadId for the thread to be edited, makes sure user is authorized and allowed to edit the
        /// thread, makes sure the title and content for the new thread is valid, updates the thread if everything is
        /// valid.
        /// </summary>
        /// <param name="forumId">id of the thread</param>
        public async Task<IActionResult> OnPostAsync(int forumId)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage);
                string errorList = string.Join(", ", errors);

                ErrorMessage = $"Something went wrong: {errorList}";
                return RedirectToPage();
            }

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a forum.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to edit a forum!");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Forum = null;
            try
            {
                Forum = await _forums.GetAsync(forumId); //Loads thread again to make sure it's still ok
                if (Forum == null)
                {
                    _logger.LogWarning("User '{user}' tried to edit a forum but the forum was not valid!",
                        CurrentUser.DisplayName);
                    return NotFound();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            var validUser = User; //Makes sure the active user is valid again
            if (validUser == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a forum '{forum}'!",
                    Forum.Name);
                return Forbid();
            }
            var isAuthorized = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //Makes sure the active user is an admin
            if (!isAuthorized)
            {
                ErrorMessage = "You are not authorized to edit that thread.";
                _logger.LogWarning("User '{User}' tried to edit a forum but is not authorized to edit that forum '{forum}'!",
                    CurrentUser.DisplayName, Forum.Name);
                return Forbid();
            }

            if (string.IsNullOrEmpty(Input.Description))
            {
                //Makes sure description is not null.
                ErrorMessage = "Description can't be empty or less than 3 characters.";
                _logger.LogWarning("User '{User}' tried to edit forum description '{old}' to new description '{new}' but description was empty or less than 3 characters.",
                    CurrentUser.DisplayName, Forum.Description, Input.Description);
                return Page();
            }
            if (string.IsNullOrEmpty(Input.Name))
            {
                //Makes sure the name is not null.
                ErrorMessage = "Name can't be empty or less than 3 characters.";
                _logger.LogWarning("User '{User}' tried to edit forum name '{old}' to new name '{new}' but name was empty or less than 3 characters.",
                    CurrentUser.DisplayName, Forum.Name, Input.Name);
                return Page();
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier); //validates user again to get their id for the update
            if (userId == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a forum '{forum}'!",
                    Forum.Name);
                return Forbid();
            }

            string oldForumName = Forum.Name;
            string? oldForumDesc = Forum.Description;
            Forum updatedForum = new Forum
            {
                Name = Input.Name,
                Description = Input.Description,
                ApplicationUserId = userId,
                Id = forumId
            };
            try
            {
                await _forums.UpdateAsync(updatedForum);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't edit this. " + e.Message;
                _logger.LogError("Could not edit forum! User '{User}' failed to edit name '{OldName}' and description '{OldDesc}' to name '{Name}' and description '{Desc}'. {ErrorMessage}"
                    ,CurrentUser.DisplayName, oldForumName, oldForumDesc, updatedForum?.Name, updatedForum?.Description, e.Message);
                return RedirectToPage();
            }
            _logger.LogInformation("User '{User}' successfully edited forum name '{OldName}' and description '{OldDesc}' to name '{Name}' and description '{Desc}'."
                ,CurrentUser.DisplayName, oldForumName, oldForumDesc, updatedForum?.Name, updatedForum?.Description);
            return RedirectToPage("./Index");
        }
    }
}
