using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums
{
    [Authorize]
    public class Details : PageModel
    {
        private readonly ILogger<Details> _logger;
        private readonly IDiscussionThreadService _threads;
        public List<DiscussionThread> Items { get; private set; } = [];
        public int ForumId {get; private set;}
        public string ForumName {get; private set;} = "this";
        public List<DiscussionThread> Authors = new();


        /// <summary>
        /// The Forum/Details page, displaying all active threads from a given forum
        /// </summary>
        /// <param name="threads">Service to manage threads</param>
        /// <param name="logger">Logging provider</param>
        public Details(IDiscussionThreadService threads, ILogger<Details> logger)
        {
            _threads = threads;
            _logger  = logger;
        }

        /// <summary>
        /// Returns a list of the active threads of selected forum on the site
        /// </summary>
        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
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
                TempData["ErrorMessage"] = "Sorry, but something went wrong." + e.Message;
                _logger.LogError("Items failure in Forum/Details: {errors}", e.Message);
                throw;
            }
            if (Items == null || Items.Count == 0)
            {
                ViewData["IfEmpty"] = "No threads have been made in this forum yet.";
            }
            return Page();
        }
    }
}
