using System;

namespace Bingo
{
    // Simple announcement broadcaster — windows subscribe to Announced and manage their own queues.
    public static class AnnouncementService
    {
        public static event Action<int>? Announced;

        public static void Announce(int number)
        {
            Announced?.Invoke(number);
        }
    }
}
