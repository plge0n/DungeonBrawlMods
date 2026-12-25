namespace ChristmasPost
{
    public static class HatStack
    {
        public static float Rise(int stolen)
        {
            int n=System.Math.Min(stolen,14);
            return n<=4 ? .68f*n : 2.72f+.18f*(n-4);
        }
    }
}
