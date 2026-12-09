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

namespace DiscussionBoard.Pages;

public class IndexModel : PageModel
{
    private readonly ILogger<Recycle> _logger;
        private readonly IForumService _forum;
        private readonly IDiscussionThreadService _thread;
        private readonly IPostService _post;
        private readonly IUserProfileService _userProfileService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationAuthorizationService  _authorizationService;

        public List<Forum> Forums { get; private set; } = new();
        public List<DiscussionThread> Threads { get; private set; } = new();
        public List<Post> Posts { get; private set; } = new();
        public List<ApplicationUser> Users { get; private set; } = new();
        public ApplicationUser? CurrentUser;

        public int ForumsCount = 0;
        public int ThreadsCount = 0;
        public int PostsCount = 0;
        public int UsersCount = 0;

        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;
        [TempData]
        public string Message {get; set;} = string.Empty;

        /// <summary>
        /// The Recycle page setup.
        /// </summary>
        /// <param name="forum">Service to manage forum</param>
        /// <param name="thread">Service to manage threads</param>
        /// <param name="post">Service to manage posts</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">User provider</param>
        /// <param name="authorizationService">Authorization provider</param>
        public IndexModel(IDiscussionThreadService thread, ILogger<Recycle> logger,
            UserManager<ApplicationUser> userManager, IApplicationAuthorizationService authorizationService,
            IPostService post, IForumService forum, IUserProfileService userProfileService)
        {
            _thread = thread;
            _logger = logger;
            _userManager = userManager;
            _authorizationService = authorizationService;
            _post = post;
            _forum = forum;
            _userProfileService = userProfileService;
        }

        /// <summary>
        /// Returns a list of the forums, threads, and posts for statistics.
        /// </summary>
        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                Forums = await _forum.GetAllAsync();
                Threads = await _thread.GetAllAsync();
                Posts = await _post.GetAllAsync();
                Users = await _userProfileService.GetAllAsync();

                ForumsCount = Forums.Count;
                ThreadsCount = Threads.Count;
                PostsCount = Posts.Count;
                UsersCount = Users.Count;

            }
            catch (Exception e)
            {
                _logger.LogWarning("Something went wrong loading stats: {e}", e.Message);
                Console.WriteLine(e);
                throw;
                return Page();
            }

            return Page();
        }
}
