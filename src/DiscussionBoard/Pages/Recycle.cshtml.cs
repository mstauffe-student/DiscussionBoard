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

namespace DiscussionBoard.Pages
{
    [Authorize]
    public class Recycle : PageModel
    {
        private readonly ILogger<Recycle> _logger;
        private readonly IForumService _forum;
        private readonly IDiscussionThreadService _thread;
        private readonly IPostService _post;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationAuthorizationService  _authorizationService;

        public List<Forum> DeletedForums { get; private set; } = new();
        public List<DiscussionThread> DeletedThreads { get; private set; } = new();
        public List<Post> DeletedPosts { get; private set; } = new();
        public ApplicationUser? CurrentUser;
        public Boolean UserIsAdmin = false;
        public Boolean UserIsOwnerOrAdmin = false;
        [BindProperty]
        public RecycleInputHelper Input { get; set; }
        [BindProperty]
        public int ForumId { get; set; }
        [BindProperty]
        public int ThreadId { get; set; }
        [BindProperty]
        public int PostId { get; set; }
        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;
        [TempData]
        public string Message {get; set;} = string.Empty;

        /// <summary>
        /// The Recycle page setup constructor.
        /// </summary>
        /// <param name="forum">Service to manage forum</param>
        /// <param name="thread">Service to manage threads</param>
        /// <param name="post">Service to manage posts</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">User provider</param>
        /// <param name="authorizationService">Authorization provider</param>
        public Recycle(IDiscussionThreadService thread, ILogger<Recycle> logger,
            UserManager<ApplicationUser> userManager, IApplicationAuthorizationService authorizationService,
            IPostService post, IForumService forum)
        {
            _thread = thread;
            _logger = logger;
            _userManager = userManager;
            _authorizationService = authorizationService;
            _post = post;
            _forum = forum;
        }

        /// <summary>
        /// Returns a list of the deleted forums, threads, and posts for an owner
        /// or admin to restore.
        /// </summary>
        public async Task<IActionResult> OnGetAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null)
            {
                //Stops an unauthorized user from making a post.
                return RedirectToPage();
            }
            UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
            try
            {
                if (UserIsAdmin)
                {
                    DeletedForums = await _forum.GetAllDeletedAsync();
                }
                List<DiscussionThread> threads = await _thread.GetAllDeletedAsync();
                foreach (DiscussionThread thread in threads)
                {
                    var result = await _authorizationService.CanEditAsync(User, thread);
                    if (result)
                    {
                        DeletedThreads.Add(thread);
                    }
                }
                List<Post> posts = await _post.GetAllDeletedAsync();
                foreach (Post post in posts)
                {
                    var result = await _authorizationService.CanEditAsync(User, post);
                    if (result)
                    {
                        DeletedPosts.Add(post);
                    }
                }

            }
            catch (Exception e)
            {
                ErrorMessage = "Sorry, but something went wrong." + e.Message;
                _logger.LogError("Items failure in Forum/Index: {error}", e.Message);
                throw;
            }
            Input = new RecycleInputHelper() //binds Input
            {
                ForumId = ForumId,
                ThreadId = ThreadId,
                PostId = PostId
            };
            return Page();
        }

        /// <summary>
        /// Allows a forum to be restored from deletion on button press 'restore'. Admin only.
        /// </summary>
        public async Task<IActionResult> OnPostForumRestoreAsync()
        {
            Forum? logThread = await _forum.GetAsync(Input.ForumId);

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore a forum '{forum}' in Recycle page",
                    logThread?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
            if (!UserIsAdmin)
            {
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore a forum '{forum}' in Recycle page",
                    logThread?.Name);
                return RedirectToPage();
            }

            Forum? forum = await _forum.GetAsync(Input.ForumId);
            if (forum == null)
            {
                ErrorMessage = "No forums to remove!";
                return RedirectToPage();
            }

            Forum restoreForum = new Forum
            {
                Name = forum.Name,
                DeletedBy = string.Empty,
                DeletedOn = null,
                Id = forum.Id,
            };
            try
            {
                await _forum.RestoreAsync(restoreForum);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore that forum: {e.Message}";
                _logger.LogError(
                    "Could not restore forum! User '{User}' failed to restore forum '{thread}' in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, logThread?.Name, e.Message);
                return RedirectToPage();
            }
            Message = $"You successfully restored a forum: {forum.Name}";
            _logger.LogInformation("User '{User}' successfully restored the forum '{forum}' in Recycle page."
                ,CurrentUser.DisplayName, logThread?.Name);
            return RedirectToPage();
        }

        /// <summary>
        /// Allows all forums to be restored from deletion on button press 'restore all'. Admin Only!
        /// </summary>
         public async Task<IActionResult> OnPostRestoreAllForumsAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all forums in Recycle page");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
            if (!UserIsAdmin)
            {
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all forums in Recycle page");
                return RedirectToPage();
            }
            try
            {
                await _forum.RestoreAllAsync();
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore forums: {e.Message}";
                _logger.LogError(
                    "Could not restore! User '{User}' failed to restore all forums in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, e.Message);
                return RedirectToPage();
            }
            Message = "You successfully restored all forums";
            _logger.LogInformation("User '{User}' successfully restored all forums in Recycle page."
                ,CurrentUser.DisplayName);
            return RedirectToPage();
        }

        /// <summary>
        /// Allows a thread to be restored from deletion on button press 'restore'.
        /// </summary>
        public async Task<IActionResult> OnPostThreadRestoreAsync()
        {
            DiscussionThread? logThread = await _thread.GetAsync(Input.ThreadId);

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore a thread '{thread.Title}' in Recycle page",
                    logThread?.Title);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            DiscussionThread? thread = await _thread.GetAsync(Input.ThreadId);
            if (thread == null)
            {
                ErrorMessage = "No threads to remove!";
                return RedirectToPage();
            }
            DiscussionThread restoreThread = new DiscussionThread
            {
                Title = thread.Title,
                DeletedBy = string.Empty,
                DeletedOn = null,
                Id = thread.Id,
            };
            try
            {
                await _thread.RestoreAsync(restoreThread);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore that thread: {e.Message}";
                _logger.LogError(
                    "Could not restore thread! User '{User}' failed to restore thread '{thread}' in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, logThread?.Title, e.Message);
                return RedirectToPage();
            }
            Message = $"You successfully restored a thread: {thread.Title}";
            _logger.LogInformation("User '{User}' successfully restored the thread '{thread}' in Recycle page."
                ,CurrentUser.DisplayName, logThread?.Title);
            return RedirectToPage();
        }

        /// <summary>
        /// Allows all threads to be restored from deletion on button press 'restore all'. Admin Only.
        /// </summary>
        public async Task<IActionResult> OnPostRestoreAllThreadsAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all threads in Recycle page");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
            if (!UserIsAdmin)
            {
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all threads in Recycle page");
                return RedirectToPage();
            }
            try
            {
                await _thread.RestoreAllAsync();
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore threads: {e.Message}";
                _logger.LogError(
                    "Could not restore! User '{User}' failed to restore all threads in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, e.Message);
                return RedirectToPage();
            }
            Message = "You successfully restored all threads";
            _logger.LogInformation("User '{User}' successfully restored all threads in Recycle page."
                ,CurrentUser.DisplayName);
            return RedirectToPage();
        }

        /// <summary>
        /// Allows a post to be restored from deletion on button press 'restore'.
        /// </summary>
         public async Task<IActionResult> OnPostPostRestoreAsync()
        {
            Post? logPost = await _post.GetAsync(Input.PostId);

            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore a post '{post}' in Recycle page",
                    logPost?.Title);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Post? post = await _post.GetAsync(Input.PostId);
            if (post == null)
            {
                ErrorMessage = "No posts to remove!";
                return RedirectToPage();
            }

            Post restorePost = new Post
            {
                Title = post.Title,
                DeletedBy = string.Empty,
                DeletedOn = null,
                Id = post.Id,
            };
            try
            {
                await _post.RestoreAsync(restorePost);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore that post {post.Title}: {e.Message}";
                _logger.LogError(
                    "Could not restore post! User '{User}' failed to restore post '{post}' in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, logPost?.Title, e.Message);
                return RedirectToPage();
            }
            Message = $"You successfully restored a post: {post.Title}";
            _logger.LogInformation("User '{User}' successfully restored the post '{post}' in Recycle page."
                ,CurrentUser.DisplayName, logPost?.Title);
            return RedirectToPage();
        }

        /// <summary>
        /// Allows a posts to be restored from deletion on button press 'restore all'. Admin only.
        /// </summary>
        public async Task<IActionResult> OnPostRestoreAllPostsAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) //Sets up for logging
            {
                //Stops an unauthorized user from restoring stuff
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all posts in Recycle page");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            UserIsAdmin = await _userManager.IsInRoleAsync(CurrentUser, ApplicationRoles.Admin); //checks if chosen user is an admin
            if (!UserIsAdmin)
            {
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to restore all posts in Recycle page");
                return RedirectToPage();
            }
            try
            {
                await _post.RestoreAllAsync();
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = $"Something went wrong. Couldn't restore posts: {e.Message}";
                _logger.LogError(
                    "Could not restore! User '{User}' failed to restore all posts in Recycle page: {ErrorMessage}"
                    , CurrentUser.DisplayName, e.Message);
                return RedirectToPage();
            }
            Message = "You successfully restored all posts";
            _logger.LogInformation("User '{User}' successfully restored all posts in Recycle page."
                ,CurrentUser.DisplayName);
            return RedirectToPage();
        }
    }
}
