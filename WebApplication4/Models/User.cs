using Microsoft.AspNetCore.Identity;

namespace WebApplication4.Models
{
    public class User : IdentityUser
    {
        public int Year { get; set; }
        public List<Post> Posts { get; set; } = new List<Post>();
        public bool IsBlocked { get; set; } = false;

        // Friend relationships - requests sent by this user
        public List<Friend> SentFriendRequests { get; set; } = new List<Friend>();

        // Friend relationships - requests received by this user
        public List<Friend> ReceivedFriendRequests { get; set; } = new List<Friend>();
    }
}
