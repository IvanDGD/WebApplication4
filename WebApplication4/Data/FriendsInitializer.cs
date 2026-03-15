using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Data
{
    public class FriendsInitializer
    {
        public static async Task InitializeAsync(ApplicationContext context)
        {
            if (context.Friends.Any())
            {
                return;
            }

            // Sample friend requests can be added here if needed
            await context.SaveChangesAsync();
        }
    }
}
