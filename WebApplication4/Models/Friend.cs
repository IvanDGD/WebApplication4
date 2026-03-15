namespace WebApplication4.Models
{
    public class Friend
    {
        public int Id { get; set; }
        public string RequesterId { get; set; }
        public User? Requester { get; set; }
        public string AddresseeId { get; set; }
        public User? Addressee { get; set; }
        public FriendRequestStatus Status { get; set; }
        public DateTime RequestDate { get; set; }
    }

    public enum FriendRequestStatus
    {
        Pending,
        Accepted,
        Rejected
    }
}
