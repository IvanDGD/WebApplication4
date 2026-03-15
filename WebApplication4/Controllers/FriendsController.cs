using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers
{
    [Authorize]
    public class FriendsController : Controller
    {
        private readonly ApplicationContext _context;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<FriendsController> _logger;

        public FriendsController(ApplicationContext context, UserManager<User> userManager, ILogger<FriendsController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // List of accepted friends
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var friends = await _context.Friends
                .Where(f => (f.RequesterId == currentUser.Id || f.AddresseeId == currentUser.Id) &&
                       f.Status == FriendRequestStatus.Accepted)
                .Include(f => f.Requester)
                .Include(f => f.Addressee)
                .ToListAsync();

            // Filter out friendships where the other user is blocked
            var visibleFriends = friends.Where(f =>
            {
                var otherUser = f.RequesterId == currentUser.Id ? f.Addressee : f.Requester;
                return otherUser != null && !otherUser.IsBlocked;
            }).ToList();

            return View(visibleFriends);
        }

        // List of pending friend requests (received)
        public async Task<IActionResult> Requests()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            var requests = await _context.Friends
                .Where(f => f.AddresseeId == currentUser.Id && f.Status == FriendRequestStatus.Pending)
                .Include(f => f.Requester)
                .OrderByDescending(f => f.RequestDate)
                .ToListAsync();

            return View(requests);
        }

        // Send friend request (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendRequest(string userId)
        {
            _logger.LogInformation("SendRequest called for userId={UserId}", userId);

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                _logger.LogWarning("SendRequest: current user is null (not authenticated)");
                return Unauthorized();
            }

            if (currentUser.Id == userId)
            {
                TempData["Error"] = "You cannot send a friend request to yourself.";
                return RedirectToAction("AllUsers", "Users");
            }

            var addressee = await _userManager.FindByIdAsync(userId);
            if (addressee == null)
            {
                _logger.LogWarning("SendRequest: addressee not found: {UserId}", userId);
                return NotFound();
            }

            if (currentUser.IsBlocked)
            {
                TempData["Error"] = "Your account is blocked. You cannot send friend requests.";
                return RedirectToAction("AllUsers", "Users");
            }

            if (addressee.IsBlocked)
            {
                TempData["Error"] = "This user is blocked and cannot receive friend requests.";
                return RedirectToAction("AllUsers", "Users");
            }

            var existingRequest = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    (f.RequesterId == currentUser.Id && f.AddresseeId == userId && f.Status == FriendRequestStatus.Pending) ||
                    (f.RequesterId == userId && f.AddresseeId == currentUser.Id && f.Status == FriendRequestStatus.Pending));

            if (existingRequest != null)
            {
                TempData["Error"] = "Friend request already sent or pending.";
                return RedirectToAction("AllUsers", "Users");
            }

            // Check if already friends
            var isFriend = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    ((f.RequesterId == currentUser.Id && f.AddresseeId == userId) ||
                     (f.RequesterId == userId && f.AddresseeId == currentUser.Id)) &&
                    f.Status == FriendRequestStatus.Accepted);

            if (isFriend != null)
            {
                TempData["Error"] = "You are already friends with this user.";
                return RedirectToAction("AllUsers", "Users");
            }

            var friendRequest = new Friend
            {
                RequesterId = currentUser.Id,
                AddresseeId = userId,
                Status = FriendRequestStatus.Pending,
                RequestDate = DateTime.UtcNow
            };

            _context.Friends.Add(friendRequest);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Friend request sent successfully.";
            return RedirectToAction("AllUsers", "Users");
        }

        // Accept friend request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var friendRequest = await _context.Friends.FindAsync(id);
            if (friendRequest == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (friendRequest.AddresseeId != currentUser.Id)
                return Forbid();

            // Check if current user is blocked
            if (currentUser.IsBlocked)
            {
                TempData["Error"] = "Your account is blocked. You cannot accept friend requests.";
                return RedirectToAction("Requests");
            }

            // Load the requester to check if they are blocked
            var requester = await _userManager.FindByIdAsync(friendRequest.RequesterId);
            if (requester != null && requester.IsBlocked)
            {
                TempData["Error"] = "This user is blocked. You cannot accept their friend request.";
                return RedirectToAction("Requests");
            }

            friendRequest.Status = FriendRequestStatus.Accepted;
            _context.Friends.Update(friendRequest);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Friend request accepted.";
            return RedirectToAction("Requests");
        }

        // Reject friend request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var friendRequest = await _context.Friends.FindAsync(id);
            if (friendRequest == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (friendRequest.AddresseeId != currentUser.Id)
                return Forbid();

            _context.Friends.Remove(friendRequest);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Friend request rejected.";
            return RedirectToAction("Requests");
        }

        // Remove friend
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var friendship = await _context.Friends.FindAsync(id);
            if (friendship == null)
                return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (friendship.RequesterId != currentUser.Id && friendship.AddresseeId != currentUser.Id)
                return Forbid();

            // Check if current user is blocked
            if (currentUser.IsBlocked)
            {
                TempData["Error"] = "Your account is blocked. You cannot remove friends.";
                return RedirectToAction("Index");
            }

            _context.Friends.Remove(friendship);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Friend removed successfully.";
            return RedirectToAction("Index");
        }
    }
}
