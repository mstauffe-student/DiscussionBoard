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

namespace DiscussionBoard.Pages.Discussions
{
    [Authorize]
    [ValidateAntiForgeryToken]
    public class ThreadEditModel : PageModel
    {
        private readonly IDiscussionThreadService _threads;
        private readonly ILogger<ThreadEditModel> _logger;
        private readonly IApplicationAuthorizationService _auth;
        [BindProperty] public DiscussionEditViewModel Input { get; set; } = new();

        public DiscussionBase? Thread;

        private readonly UserManager<ApplicationUser> _userManager;
        public ApplicationUser? CurrentUser;
        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;
        [TempData]
        public string Message {get; set;} = string.Empty;

        public int BackId;

        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="threads">Service to manage threads</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">Service to manage users</param>
        /// <param name="auth">Service to manage authorization</param>
        public ThreadEditModel(IDiscussionThreadService threads, ILogger<ThreadEditModel> logger,
            IApplicationAuthorizationService auth,
            UserManager<ApplicationUser> userManager)
        {
            _threads = threads;
            _logger = logger;
            _auth = auth;
            _userManager = userManager;
        }

        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="threadId">id of the thread</param>
        public async Task<IActionResult> OnGetAsync(int threadId)
        {
            DiscussionThread? threadLog = null; //for logging
            Forum? forumLog = null; //for logging
            try
            {
                threadLog = await _threads.GetAsync(threadId); //For logging
                if (threadLog != null)
                {
                    forumLog = await _threads.GetThreadForumAsync(threadLog.ForumId); //For logging
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load thread or forum for logging.");
                throw;
            }
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a post.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to edit a thread in '{forum}'!", forumLog.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Thread = null;
            try
            {
                Thread = await _threads.GetAsync(threadId); //Loads thread to be edited
                if (Thread == null)
                {
                    _logger.LogWarning("User '{User}' tried to edit an invalid thread in forum '{forum}'!"
                        , CurrentUser.DisplayName, forumLog?.Name);
                    ErrorMessage = "Could not find that thread.";
                    return NotFound();
                }
                if(Thread.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to edit deleted thread '{thread}' in forum '{forum}'!"
                        , CurrentUser.DisplayName, Thread?.Title, forumLog?.Name);
                    ErrorMessage = "That thread is deleted.";
                    return NotFound();
                }
                if (forumLog.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to edit thread '{thread}' of deleted forum '{forum}'!"
                        , CurrentUser.DisplayName, Thread?.Title, forumLog?.Name);
                    ErrorMessage = "That thread's forum is deleted.";
                    return NotFound();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            DiscussionThread? forumthreadId = null; //logging
            Forum? forumOfThread = null; //for logging
            try
            {
                forumthreadId = await _threads.GetAsync(threadId);
                forumOfThread = await _threads.GetThreadForumAsync(forumthreadId.ForumId); //For logging
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load thread or forum for logging.");
                throw;
            }

            var user = User; //Makes sure the active user is valid
            if (user == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a thread '{thread}'! Within in forum '{forum}'",
                    Thread.Title, forumOfThread?.Name);
                return Forbid();
            }

            var isAuthorized =
                await _auth.CanEditAsync(user, Thread); //Makes sure the active user is allowed to edit the thread
            if (!isAuthorized)
            {
                ErrorMessage = "You are not authorized to edit that thread.";
                _logger.LogWarning(
                    "User '{User}' tried to edit a thread but is not authorized to edit that thread '{thread}'! Within forum '{forum}'",
                    CurrentUser.DisplayName, Thread.Title, forumOfThread.Name);
                return Forbid();
            }

            BackId = forumLog.Id;
            return Page();
        }

        /// <summary>
        /// Takes a threadId for the thread to be edited, makes sure user is authorized and allowed to edit the
        /// thread, makes sure the title and content for the new thread is valid, updates the thread if everything is
        /// valid.
        /// </summary>
        /// <param name="threadId">id of the thread</param>
        public async Task<IActionResult> OnPostAsync(int threadId)
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from making a post.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to edit a thread!");
                return RedirectToPage();
            }

            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Thread = null;
            try
            {
                Thread = await _threads.GetAsync(threadId); //Loads thread again to make sure it's still ok
                if (Thread == null)
                {
                    _logger.LogWarning("User '{user}' tried to edit a thread but the thread was not valid!",
                        CurrentUser.DisplayName);
                    return NotFound();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            DiscussionThread? forumthreadId = null; //logging
            Forum? forumOfThread = null; //for logging
            try
            {
                forumthreadId = await _threads.GetAsync(threadId);
                forumOfThread = await _threads.GetThreadForumAsync(forumthreadId.ForumId); //For logging
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load thread or forum for logging.");
                throw;
            }

            var validUser = User; //Makes sure the active user is valid again
            if (validUser == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a thread '{thread}'! Within in forum '{forum}'",
                    Thread.Title, forumOfThread?.Name);
                return Forbid();
            }

            var isAuthorized =
                await _auth.CanEditAsync(validUser, Thread); //Makes sure the active user is allowed to edit the thread
            if (!isAuthorized)
            {
                ErrorMessage = "You are not authorized to edit that thread.";
                _logger.LogWarning(
                    "User '{User}' tried to edit a thread but is not authorized to edit that thread '{thread}'! Within forum '{forum}'",
                    CurrentUser.DisplayName, Thread.Title, forumOfThread.Name);
                return Forbid();
            }

            if (string.IsNullOrEmpty(Input.Content))
            {
                //Makes sure content is not null.
                ErrorMessage = "Content can't be empty or less than 3 characters.";
                _logger.LogWarning(
                    "User '{User}' tried to edit thread content '{old}' to new thread content '{new}' in forum '{forum}', but content was empty or less than 3 characters.",
                    CurrentUser.DisplayName, Thread.Content, Input.Content, forumOfThread?.Name);
                return Page();
            }

            if (string.IsNullOrEmpty(Input.Title))
            {
                //Makes sure the title has a name.
                ErrorMessage = "Title can't be empty or less than 3 characters.";
                _logger.LogWarning(
                    "User '{User}' tried to edit thread title '{old}' to new thread title '{new}' in forum '{forum}', but title was empty or less than 3 characters.",
                    CurrentUser.DisplayName, Thread.Title, Input.Title, forumOfThread?.Name);
                return Page();
            }

            string userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier); //validates user again to get their id for the update
            if (userId == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a thread '{thread}'! Within in forum '{forum}'",
                    Thread.Title, forumOfThread?.Name);
                return Forbid();
            }

            string oldThreadTitle = Thread.Title;
            string? oldThreadContent = Thread.Content;
            DiscussionThread updatedThread = new DiscussionThread
            {
                Title = Input.Title,
                Content = Input.Content,
                Id = threadId
            };
            try
            {
                await _threads.UpdateAsync(updatedThread);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't edit this. " + e.Message;
                _logger.LogError(
                    "Could not edit thread! User '{User}' failed to edit thread title '{OldTitle}' and content '{OldContent}' to title '{Title}' and content '{Content}' in forum '{forum}'. {ErrorMessage}"
                    , CurrentUser.DisplayName, oldThreadTitle, oldThreadContent, updatedThread?.Title,
                    updatedThread?.Content, forumOfThread?.Name, e.Message);
                return RedirectToPage();
            }
            Message = "You have successfully edited a thread!";
            _logger.LogInformation(
                "User '{User}' successfully edited thread title '{OldTitle}' and content '{OldContent}' to title '{Title}' and content '{Content}' in forum '{forum}'"
                , CurrentUser.DisplayName, oldThreadTitle, oldThreadContent, updatedThread?.Title,
                updatedThread?.Content, forumOfThread?.Name);

            Forum forum = await _threads.GetThreadForumAsync(threadId);
            return RedirectToPage("/Forums/Details", new { id = forumOfThread?.Id });
        }
    }
}
