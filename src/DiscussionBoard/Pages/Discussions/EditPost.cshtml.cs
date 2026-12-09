using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;

namespace DiscussionBoard.Pages.Discussions
{
    [Authorize]
    [ValidateAntiForgeryToken]
    public class EditPostModel : PageModel
    {
        private readonly IDiscussionThreadService _threads;
        private readonly ILogger<EditPostModel> _logger;
        private readonly IApplicationAuthorizationService _auth;
        private readonly IPostService _posts;
        [BindProperty]
        public DiscussionEditViewModel Input { get; set; } = new();

        public DiscussionBase? Thread;
        public Post? Post;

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
        /// <param name="posts">Service to manage posts</param>
        /// <param name="auth">Service to manage authorization</param>
        public EditPostModel(IDiscussionThreadService threads, IApplicationAuthorizationService auth, ILogger<EditPostModel> logger
        , IPostService posts, UserManager<ApplicationUser> userManager)
        {
            _threads = threads;
            _auth = auth;
            _logger = logger;
            _posts = posts;
            _userManager = userManager;
        }

        /// <summary>
        /// Loads post and makes sure its valid, checks if user is authorized, loads input.
        /// </summary>
        ///<param name="threadId">id of the thread</param>
        /// <param name="postId">id of the post</param>
        public async Task<IActionResult> OnGetAsync(int threadId, int postId)
        {
            BackId =  threadId;
            DiscussionThread? threadOfPost = null; //for logging
            Forum? forumOfPost = null; //for logging
            try
            {
                threadOfPost = await _posts.GetPostThreadAsync(threadId); //For logging
                if (threadOfPost != null)
                {
                    forumOfPost = await _posts.GetPostForumAsync(threadOfPost.ForumId); //For logging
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
                _logger.LogWarning("An unauthorized user tried to edit a post/reply!");
                return RedirectToPage();
            }
            if (string.IsNullOrEmpty(CurrentUser.DisplayName))
            {
                CurrentUser.DisplayName = "Unconfigured User";
            }

            Thread = null;
            Post = null;
            try
            {
                Thread = await _threads.GetAsync(threadId);
                Post = await _posts.GetAsync(postId);
                if (Post == null || Post.DiscussionThreadId != threadId || Thread == null) //makes sure post and thread are still valid
                {
                    _logger.LogWarning("User '{User}' tried to edit a post/reply but the thread or post/reply was not valid!",
                        CurrentUser.DisplayName);
                    ErrorMessage = "Couldn't find that post.";
                    return NotFound();
                }
                if(Post.IsDeleted)
                {
                    _logger.LogWarning("User '{User}' tried to edit deleted post '{post}' in thread '{thread}' forum '{forum}'!"
                        , CurrentUser.DisplayName, Post?.Content, threadOfPost.Title, forumOfPost?.Name);
                    ErrorMessage = "That post is deleted.";
                    return NotFound();
                }
                if (Post.ParentPost != null)
                {
                    if (Post.ParentPost.IsDeleted)
                    {
                        _logger.LogWarning("User '{User}' tried to edit post '{post}' of deleted parent in thread '{thread}' in forum '{forum}'!"
                            , CurrentUser.DisplayName, Post?.Content, threadOfPost.Title, forumOfPost?.Name);
                        ErrorMessage = "That post's parent is deleted. Can't access this, sorry.";
                        return NotFound();
                    }
                }
                if (Post.DiscussionThread != null || forumOfPost != null)
                {
                    if (Post.DiscussionThread.IsDeleted)
                    {
                        _logger.LogWarning("User '{User}' tried to edit post '{post}' of deleted thread '{thread}' in forum '{forum}'!"
                            , CurrentUser.DisplayName, Post?.Content, threadOfPost.Title, forumOfPost?.Name);
                        ErrorMessage = "That post's thread is deleted. Can't access this, sorry.";
                        return NotFound();
                    }
                    if (Post.DiscussionThread.Forum.IsDeleted)
                    {
                        _logger.LogWarning("User '{User}' tried to edit post '{post}' in thread '{thread}' of deleted forum '{forum}'!"
                            , CurrentUser.DisplayName, Post?.Content, threadOfPost.Title, forumOfPost?.Name);
                        ErrorMessage = "That post's forum is deleted. Can't access this, sorry.";
                        return NotFound();
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            DiscussionThread? threadOfPostEdit = null; //for logging
            Forum? forumOfPostEdit = null; //for logging
            try
            {
                threadOfPostEdit = await _posts.GetPostThreadAsync(threadId); //For logging
                if (threadOfPostEdit != null)
                {
                    forumOfPostEdit = await _posts.GetPostForumAsync(threadOfPostEdit.ForumId); //For logging
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load thread or forum for logging.");
                throw;
            }

            var user = User; //makes sure user is valid
            if (user == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a post/reply '{post}'! Within thread '{thread}' in forum '{forum}'",
                    Post.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name);
                return Forbid();
            }

            var isAuthorized = await _auth.CanEditAsync(user, Post); //makes sure user is allowed to edit the post
            if (!isAuthorized)
            {
                ErrorMessage= "You are not authorized to edit that post/reply.";
                _logger.LogWarning("User '{User}' tried to edit a post/reply but is not authorized to edit that post/reply '{post}'! Within thread '{thread}' in forum '{forum}'",
                    CurrentUser.DisplayName, Post.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name);
                return Forbid();
            }

            Input = new DiscussionEditViewModel //binds Input
            {
                Title = "Edited Title", //Posts don't really have a title
            };
            return Page();
        }

        /// <summary>
        /// Loads post and makes sure its valid, makes sure user is valid, makes sure new content for post is valid,
        /// updates the post is everything is valid.
        /// </summary>
        ///<param name="threadId">id of the thread</param>
        /// <param name="postId">id of the post</param>
        public async Task<IActionResult> OnPostAsync(int threadId, int postId)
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
            Post = null;
            try
            {
                Thread = await _threads.GetAsync(threadId);
                Post = await _posts.GetAsync(postId);
                if (Post == null || Post.DiscussionThreadId != threadId || Thread == null) //makes sure post and thread are still valid
                {
                    _logger.LogWarning("User '{user}' tried to edit a post/reply but the thread or post/reply was not valid!",
                        CurrentUser.DisplayName);
                    return NotFound();
                }

            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }

            DiscussionThread? threadOfPostEdit = null; //for logging
            Forum? forumOfPostEdit = null; //for logging
            try
            {
                threadOfPostEdit = await _posts.GetPostThreadAsync(threadId); //For logging
                if (threadOfPostEdit != null)
                {
                    forumOfPostEdit = await _posts.GetPostForumAsync(threadOfPostEdit.ForumId);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                _logger.LogError("Could not load thread or forum for logging.");
                throw;
            }

            var user = User; //makes sure user is valid again
            if (user == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a post/reply '{post}'! Within thread '{thread}' in forum '{forum}'",
                    Post.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name);
                return Forbid();
            }

            var isAuthorized = await _auth.CanEditAsync(user, Post); //makes sure user is allowed to edit post again
            if (!isAuthorized)
            {
                ErrorMessage = "You are not authorized to edit that post/reply.";
                _logger.LogWarning("User '{User}' tried to edit a post/reply but is not authorized to edit that post/reply '{post}'! Within thread '{thread}' in forum '{forum}'",
                     CurrentUser.DisplayName, Post.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name);
                return Forbid();
            }

            if (string.IsNullOrEmpty(Input.Content))
            {
                //Makes sure content is not null.
                ErrorMessage = "Content can't be empty or less than 3 characters.";
                _logger.LogWarning("User '{User}' tried to edit post/reply '{post}' to new post/reply '{new}' in thread '{thread}' in forum '{forum}', but it was empty or less than 3 characters.",
                    CurrentUser.DisplayName, Post.Content, Input.Content,  threadOfPostEdit?.Content, forumOfPostEdit?.Name);
                return Page();
            }

            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier); //validates user for their id for the update
            if (userId == null)
            {
                ErrorMessage = "Sorry, but you're not authorized.";
                _logger.LogWarning("An unauthorized user tried to edit a post/reply! Within thread '{thread}' in forum '{forum}'",
                    threadOfPostEdit?.Title, forumOfPostEdit?.Name);
                return Forbid();
            }
            string? oldPost = Post.Content;
            Post updatedPost = new Post
            {
                Title = "Edited title", //Posts dont really have titles
                Content = Input.Content,
                Id = postId,
                DiscussionThreadId = threadId,

            };
            try
            {
                await _posts.UpdateAsync(updatedPost);
            }
            catch (Exception e)
            {
                //Hopefully catches if there's a database issue
                Console.WriteLine(e.Message);
                ErrorMessage = "Something went wrong. Couldn't edit this post/reply. " + e.Message;
                _logger.LogError("Could not edit post/reply! User '{User}' failed to edit post/reply '{post}' to post/reply '{new}' in thread '{thread}' in forum '{forum}'. {ErrorMessage}"
                    ,CurrentUser.DisplayName, oldPost, updatedPost?.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name, e.Message);
                return RedirectToPage();
            }
            Message = "You have successfully edited a post/reply!";
            _logger.LogInformation("User '{User}' successfully edited post/reply '{post}' to post/reply '{new}' in thread '{thread}' in forum '{forum}'.",
                CurrentUser.DisplayName, oldPost, updatedPost?.Content, threadOfPostEdit?.Title, forumOfPostEdit?.Name);
            return RedirectToPage(nameof(Details), new {id = threadId});
        }
    }
}
