using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationContext _context;
        private readonly IAuthorizationService _authService;
        private readonly UserManager<User> _userManager;

        public HomeController(ApplicationContext context, IAuthorizationService authService, UserManager<User> userManager)
        {
            _context = context;
            _authService = authService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            IQueryable<Post> query = _context.Posts
                .Where(p => !p.IsHidden)
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt);

            if (User.Identity.IsAuthenticated)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                var friendIds = await _context.Friends
                    .Where(f => (f.RequesterId == currentUser.Id || f.AddresseeId == currentUser.Id)
                                && f.Status == FriendRequestStatus.Accepted)
                    .Select(f => f.RequesterId == currentUser.Id ? f.AddresseeId : f.RequesterId)
                    .ToListAsync();

                var posts = await query
                    .Where(p =>
                        p.Visibility == PostVisibility.Public ||
                        p.UserId == currentUser.Id ||
                        (p.Visibility == PostVisibility.FriendsOnly && friendIds.Contains(p.UserId)))
                    .ToListAsync();

                return View(posts);
            }
            else
            {
                var posts = await query
                    .Where(p => p.Visibility == PostVisibility.Public)
                    .ToListAsync();

                return View(posts);
            }
        }
    }
}