namespace ChristmasPost
{
    public enum Gift { None, Cocoa, Courier, Coins }

    public sealed class Parcel
    {
        public int Count { get; private set; }
        public bool Waiting { get; private set; }
        private float next;

        public Gift Kill(float now, bool full)
        {
            if (Waiting)
            {
                Waiting = false;
                next = now + 12;
                return Gift.Coins;
            }
            if (Count < 25) Count++;
            if (Count < 25 || now < next) return Gift.None;
            Count = 0;
            next = now + 12;
            Waiting = full;
            return full ? Gift.Courier : Gift.Cocoa;
        }
    }
}
