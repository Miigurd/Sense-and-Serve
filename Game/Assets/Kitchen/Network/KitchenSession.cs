using Fusion;

namespace Kitchen.Network
{
    // The standalone configuration check never accepts guests.
    public static class KitchenSession
    {
        public const int Capacity = 3;

        public static StartGameArgs ClosedHost(string name)
        {
            return new StartGameArgs
            {
                GameMode = GameMode.Host,
                PlayerCount = Capacity,
                SessionName = name,
                IsVisible = false,
                IsOpen = false
            };
        }
    }
}
