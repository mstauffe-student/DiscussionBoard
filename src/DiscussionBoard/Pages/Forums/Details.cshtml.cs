using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums
{
    [Authorize]
    public class Details : PageModel
    {
        private readonly ILogger<Details> _logger;
        private readonly IDiscussionThreadService _threads;
        private readonly UserManager<ApplicationUser> _userManager;
        public List<DiscussionThread> Items { get; private set; } = [];
        public int ForumId {get; private set;}
        public string ForumName {get; private set;} = "this";
        public List<DiscussionThread> Authors = new();
        public ApplicationUser? CurrentUser;

        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;
        [TempData]
        public string Message {get; set;} = string.Empty;


        /// <summary>
        /// The Forum/Details page, displaying all active threads from a given forum
        /// </summary>
        /// <param name="threads">Service to manage threads</param>
        /// <param name="logger">Logging provider</param>
        public Details(IDiscussionThreadService threads, ILogger<Details> logger, UserManager<ApplicationUser> userManager)
        {
            _threads = threads;
            _logger  = logger;
            _userManager = userManager;
        }

        /// <summary>
        /// Returns a list of the active threads of selected forum on the site
        /// </summary>
        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                Forum? validForum = await _threads.GetThreadForumAsync(id);
                if (validForum == null)
                {
                    _logger.LogWarning("Could not find that forum. That forum likely doesn't exist.");
                    ErrorMessage = "Could not find that forum.";
                    return NotFound();
                }
                if(validForum.IsDeleted)
                {
                    _logger.LogWarning("User tried to access deleted forum.");
                    ErrorMessage = "That forum is deleted.";
                    return NotFound();
                }

                Authors = await _threads.GetForAuthorsAsync(); //Lets the thread access user's display name and avatar
                Items = await _threads.GetForForumAsync(id);
                ForumId = id;

                Forum name = await _threads.GetThreadForumAsync(id);
                if (name != null)
                {
                    ForumName = name.Name;
                }
            }
            catch (Exception e)
            {
                ErrorMessage = "Sorry, but something went wrong." + e.Message;
                _logger.LogError("Items failure in Forum/Details: {errors}", e.Message);
                throw;
            }
            return Page();
        }

        /// <summary>
        /// Allows a user to remove a thread.
        /// </summary>
        ///<param name="threadId">id of the thread</param>
        public async Task<IActionResult> OnPostDeleteThreadAsync(int threadId)
        {
            DiscussionThread? threadforum = null;
            Forum? forumLog = null; //for logging
            try
            {
                threadforum = await _threads.GetAsync(threadId);
                forumLog = await _threads.GetThreadForumAsync(threadforum.ForumId); //For logging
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
                _logger.LogWarning("An unauthorized user tried to remove a thread! Within forum '{forum}'",
                    forumLog?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            DiscussionThread? thread = await _threads.GetAsync(threadId);

            DiscussionThread deleteThread = new DiscussionThread
            {
                Title = thread.Title,
                DeletedBy = CurrentUser.DisplayName,
                DeletedOn = DateTimeOffset.UtcNow,
                Id = thread.Id,
            };
            try
            {
                await _threads.RemoveAsync(deleteThread);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't edit this. " + e.Message;
                _logger.LogError("Could not remove thread! User '{User}' failed to remove '{thread}' in forum '{forum}': {ErrorMessage}"
                    , CurrentUser.DisplayName, thread.Title, forumLog?.Name, e.Message);
                return RedirectToPage();
            }
            Message = $"You deleted thread: {thread.Title}.";
            _logger.LogInformation("User '{User}' successfully removed '{thread}' in forum '{forum}'."
                , CurrentUser.DisplayName, thread.Title, forumLog?.Name);
            return RedirectToPage();
        }
    }
}
