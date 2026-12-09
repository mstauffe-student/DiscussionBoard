using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions
{
    [Authorize]
    public class Details : PageModel
    {
        private readonly ILogger<Details> _logger;
        private readonly IPostService _post;
        [BindProperty]
        public UserInputModel Input { get; set; } = new();
        public List<PostTreeBuilder.Node> ReplyItems { get; private set; } = new();

        public List<Post> Authors = new();

        public DiscussionThread? ThreadAuthors;
        public ApplicationUser? CurrentUser;
        private readonly UserManager<ApplicationUser> _userManager;
        public string ThreadName {get; private set;} = "this";
        [TempData]
        public string ErrorMessage {get; set;} = string.Empty;
        [TempData]
        public string Message {get; set;} = string.Empty;

        /// <summary>
        /// default constructor to inject services.
        /// </summary>
        /// <param name="post">Service to manage posts</param>
        /// <param name="logger">Logging provider</param>
        /// <param name="userManager">Service to manage users</param>
        public Details(IPostService post, ILogger<Details> logger, UserManager<ApplicationUser> userManager)
        {
            _post = post;
            _logger  = logger;
            _userManager = userManager;

        }


        /// <summary>
        /// Returns a list of the active posts of selected thread on the site
        /// </summary>
        public async Task<IActionResult> OnGetAsync(int id)
        {
            DiscussionThread? threadLog = null; //for logging
            Forum? forumLog = null; //for logging
            try
            {
                threadLog = await _post.GetPostThreadAsync(id); //For logging
                if (threadLog != null)
                {
                    forumLog = await _post.GetPostForumAsync(threadLog.ForumId); //For logging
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
                _logger.LogWarning("An unauthorized user tried access a discussion in '{thread}' in forum '{forum}'!",
                    threadLog?.Title, forumLog?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }
            try
            {
                DiscussionThread? validThread = await _post.GetPostThreadAsync(id);
                if (validThread == null)
                {
                    _logger.LogWarning("User '{User}' tried to access an invalid thread in forum '{forum}'!"
                        , CurrentUser.DisplayName, forumLog?.Name);
                    ErrorMessage = "Could not find that thread.";
                    return NotFound();
                }
                if(validThread.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to access deleted thread '{thread}' in forum '{forum}'!"
                        , CurrentUser.DisplayName, validThread?.Title, forumLog?.Name);
                    ErrorMessage = "That thread is deleted.";
                    return NotFound();
                }
                if (validThread.Forum.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to access thread '{thread}' of deleted forum '{forum}'!"
                        , CurrentUser.DisplayName, validThread?.Title, forumLog?.Name);
                    ErrorMessage = "That thread's forum is deleted. Can't access this, sorry.";
                    return NotFound();
                }

                ThreadAuthors = await _post.GetPostThreadAsync(id); //Allows thread to access user data for name and avatar
                Authors = await _post.GetForAuthorsAsync(); //Allows posts to access user data for name and avatar
                ReplyItems = PostTreeBuilder.Build(await _post.GetForThreadAsync(id));

                DiscussionThread? name = await _post.GetPostThreadAsync(id);
                if (name != null)
                {
                    ThreadName = name.Title;
                }
            }
            catch (Exception e)
            {
                ErrorMessage = "Sorry, but something went wrong with loading the posts, replies, " +
                               "and authors." + e.Message;
                _logger.LogError("Failure to load replies and authors Discussions/Details. {Message}", e.Message);
                throw;
            }
            if (ReplyItems == null  || ReplyItems.Count == 0)
            {
                TempData["ThreadPostEmpty"] = "No posts have been made in this thread yet.";
            }
            return Page();
        }

        /// <summary>
        /// Allows a user to add a post to a thread. Users can only add content.
        /// </summary>
        /// <param name="id">id of the thread</param>
        /// <param name="content">post content to be added</param>
        public async Task<IActionResult> OnPostCreate(int id, string content)
        {
            DiscussionThread? threadOfPost = null; //for logging
            Forum? forumOfPost = null; //for logging
            try
            {
                threadOfPost = await _post.GetPostThreadAsync(id); //For logging
                if (threadOfPost != null)
                {
                    forumOfPost = await _post.GetPostForumAsync(threadOfPost.ForumId); //For logging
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
                TempData["ThreadPostError"] = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to create a post! Within thread '{thread}' in forum '{forum}'",
                    threadOfPost?.Title, forumOfPost?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }


            if (content == null || content == string.Empty)
            {
                //Makes sure a post is actually saying something.
                ErrorMessage = "Post can't be empty or less than 3 characters.";
                _logger.LogWarning("User '{User}' tried to create post '{content}' in thread '{thread}' in forum '{forum}' that's empty or less than 3 characters.",
                    CurrentUser.DisplayName, Input.Content, threadOfPost?.Title, forumOfPost?.Name);
                return RedirectToPage();
            }

            string? user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user == null)
            {
                //Stops an unauthorized user from making a post.
                ErrorMessage = "Sorry, but you are not authorized!";
                _logger.LogWarning("An unauthorized user tried to create a post! Within thread '{thread}' in forum '{forum}'",
                    threadOfPost?.Title, forumOfPost?.Name);
                return RedirectToPage();
            }
            else
            {
                Input.Content = content;
                Post post = new Post()
                {
                    Title = "",
                    Content = Input.Content,
                    ApplicationUserId = user,
                    CreatedAt = DateTimeOffset.UtcNow,
                    IsDeleted = false,
                    DiscussionThreadId = id
                };
                try
                {
                    await _post.AddAsync(post);
                }
                catch (Exception e)
                {
                    //Hopefully catches if there's a database issue
                    Console.WriteLine(e.InnerException?.Message);
                    _logger.LogError("Could not add post! User '{User}' failed to add post '{Content}' in thread '{thread}' in forum '{forum}'. {ErrorMessage}"
                        ,CurrentUser.DisplayName, Input.Content, threadOfPost?.Title, forumOfPost?.Name, e.Message);
                    return RedirectToPage();
                }
                Message = "You have successfully created a post!";
                _logger.LogInformation("User '{User}' successfully created post '{Content}' in thread '{thread}' in forum '{forum}'.",
                    CurrentUser.DisplayName, post.Content, threadOfPost?.Title, forumOfPost?.Name);
            }

            return RedirectToPage(new
            {
                Id = id,
            });
        }

        /// <summary>
        /// Allows a user to add a reply to a post. Users can only add content.
        /// </summary>
        ///<param name="threadId">id of the thread</param>
        public async Task<IActionResult> OnPostReply(int threadId)
        {
            DiscussionThread? threadOfReply = null; //for logging
            Forum? forumOfReply = null; //for logging
            try
            {
                threadOfReply = await _post.GetPostThreadAsync(threadId); //For logging
                if (threadOfReply != null)
                {
                    forumOfReply = await _post.GetPostForumAsync(threadOfReply.ForumId);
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
                _logger.LogWarning("An unauthorized user tried to create a reply! Within thread '{thread}' in forum '{forum}'",
                    threadOfReply?.Title, forumOfReply?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            if (string.IsNullOrEmpty(Input.Content))
            {
                //Makes sure a reply is actually saying something.
                ErrorMessage = "Reply can't be empty or less than 3 characters.";
                _logger.LogWarning("User '{User}' tried to create reply '{content}' in thread '{thread}' in forum '{forum}' that's empty or less than 3 characters.",
                    CurrentUser.DisplayName, Input.Content, threadOfReply?.Title, forumOfReply?.Name);
                return RedirectToPage();
            }

            string? user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user == null)
            {
                //Stops an unauthorized user from making a post.
                ErrorMessage = "Sorry, but you are not authorized.";
                _logger.LogWarning("An unauthorized user tried to create a reply! Within thread '{thread}' in forum '{forum}'",
                    threadOfReply?.Title, forumOfReply?.Name);
                return RedirectToPage();
            }
            else
            {
                Post reply = new Post()
                {
                    Title = "",
                    Content = Input.Content,
                    ApplicationUserId = user,
                    CreatedAt = DateTimeOffset.UtcNow,
                    IsDeleted = false,
                    DiscussionThreadId = threadId,
                    ParentPostId = Input.ParentPostId
                };
                try
                {
                    await _post.AddAsync(reply);
                }
                catch (Exception e)
                {
                    //Hopefully catches if there's a database issue
                    Console.WriteLine(e.InnerException?.Message);
                    ErrorMessage = "Something went wrong. Couldn't add this reply. " + e.Message;
                    _logger.LogError("Could not add reply! User '{User}' failed to add reply '{Content}' in thread '{thread}' in forum '{forum}'. {ErrorMessage}"
                        ,CurrentUser.DisplayName, Input.Content, threadOfReply?.Title, forumOfReply?.Name, e.Message);
                    return RedirectToPage();
                }
                Message = "You have successfully created a reply!";
                _logger.LogInformation("User '{User}' successfully created reply '{Content}' in thread '{thread}' in forum '{forum}'.",
                    CurrentUser.DisplayName, reply.Content, threadOfReply?.Title, forumOfReply?.Name);
            }
            return RedirectToPage(new
            {
                threadID = threadId,
            });
        }

        /// <summary>
        /// Allows a user to remove a post/reply.
        /// </summary>
        ///<param name="postId">id of the post</param>
        public async Task<IActionResult> OnPostDeletePostAsync(int postId)
        {
            Post? postLog =  null;
            DiscussionThread? threadOfReply = null; //for logging
            Forum? forumOfReply = null; //for logging
            try
            {
                postLog = await _post.GetAsync(postId);
                if (postLog != null)
                {
                    threadOfReply = await _post.GetPostThreadAsync(postLog.DiscussionThreadId); //For logging
                }
                if (threadOfReply != null)
                {
                    forumOfReply = await _post.GetPostForumAsync(threadOfReply.ForumId); //For logging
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
                _logger.LogWarning("An unauthorized user tried to remove a post/reply! Within thread '{thread}' in forum '{forum}'",
                    threadOfReply?.Title, forumOfReply?.Name);
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Post? post = await _post.GetAsync(postId);

            Post deletePost = new Post
            {
                Title = post.Title,
                DeletedBy = CurrentUser.DisplayName,
                DeletedOn = DateTimeOffset.UtcNow,
                Id = post.Id,
            };
            try
            {
                await _post.RemoveAsync(deletePost);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't delete this post/reply: " + e.Message;
                _logger.LogError("Could not remove post/reply! User '{User}' failed to removed post '{post}' in thread '{thread}' in forum '{forum}': {ErrorMessage}"
                    , CurrentUser.DisplayName, deletePost.Content, threadOfReply?.Title, forumOfReply?.Name, e.Message);
                return RedirectToPage();
            }

            Message = "You deleted a post/reply";
            _logger.LogInformation("User '{User}' successfully removed post '{post}' in thread '{thread}' in forum '{forum}'."
                , CurrentUser.DisplayName, deletePost.Content, threadOfReply?.Title, forumOfReply?.Name);

            return RedirectToPage();
        }
    }
}
