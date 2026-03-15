using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers
{
    [Authorize]
    public class PostsController : Controller
    {
        private readonly ApplicationContext _context;
        private readonly UserManager<User> _userManager;

        public PostsController(ApplicationContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var currentUserId = currentUser.Id;

            // Get friends of current user
            var friendIds = await _context.Friends
                .Where(f => (f.RequesterId == currentUserId || f.AddresseeId == currentUserId) && 
                       f.Status == FriendRequestStatus.Accepted)
                .Select(f => f.RequesterId == currentUserId ? f.AddresseeId : f.RequesterId)
                .ToListAsync();

            // Query posts visible to current user
            var posts = await _context.Posts
                .Include(p => p.User)
                .Where(p => !p.IsHidden &&
                    (p.Visibility == PostVisibility.Public || // Public posts visible to everyone
                     p.UserId == currentUserId || // User's own posts
                     (p.Visibility == PostVisibility.FriendsOnly && friendIds.Contains(p.UserId)))) // Friends' posts marked as FriendsOnly
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var post = await _context.Posts.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id);
            if (post == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (!CanViewPost(post, currentUser))
                return Forbid();

            return View(post);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Post post)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                post.UserId = currentUser.Id;
                post.CreatedAt = DateTime.UtcNow;
                _context.Posts.Add(post);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(post);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (post.UserId != currentUser.Id && !User.IsInRole("Moderator") && !User.IsInRole("Admin"))
                return Forbid();

            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Post model)
        {
            if (id != model.Id)
                return NotFound();

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (post.UserId != currentUser.Id && !User.IsInRole("Moderator") && !User.IsInRole("Admin"))
                return Forbid();

            if (ModelState.IsValid)
            {
                post.Title = model.Title;
                post.Content = model.Content;
                post.ImageURL = model.ImageURL;
                post.Visibility = model.Visibility;
                _context.Posts.Update(post);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Moderator,Admin")]
        public async Task<IActionResult> Hide(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null)
                return NotFound();

            if (!post.Visibility.Equals(PostVisibility.Public))
                return Forbid();

            post.IsHidden = true;
            _context.Posts.Update(post);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (post.UserId != currentUser.Id && !User.IsInRole("Admin"))
                return Forbid();

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CanViewPost(Post post, User currentUser)
        {
            if (post.UserId == currentUser.Id)
                return true;

            if (post.IsHidden)
                return false;

            if (post.Visibility == PostVisibility.Public)
                return true;

            if (post.Visibility == PostVisibility.Private)
                return false;

            if (post.Visibility == PostVisibility.FriendsOnly)
            {
                var areFriends = _context.Friends
                    .Any(f => (f.RequesterId == currentUser.Id && f.AddresseeId == post.UserId ||
                              f.RequesterId == post.UserId && f.AddresseeId == currentUser.Id) &&
                         f.Status == FriendRequestStatus.Accepted);
                return areFriends;
            }

            return false;
        }
    }
}
