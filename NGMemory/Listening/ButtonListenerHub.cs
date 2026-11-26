namespace NGMemory.Listening
{
    internal static class ButtonListenerHub
    {
        private static readonly object Gate = new object();
        private static ButtonListenerSession session;
        private static int users;

        internal static bool Attach(ButtonWatch watch)
        {
            ButtonListenerSession current;

            lock (Gate)
            {
                if (users++ == 0) session = new ButtonListenerSession();

                current = session;
            }

            if (current.Add(watch)) return true;

            Release();

            return false;
        }

        internal static void Detach(ButtonWatch watch)
        {
            ButtonListenerSession current;

            lock (Gate) current = session;

            current.Remove(watch);
            Release();
        }

        private static void Release()
        {
            ButtonListenerSession idle = null;

            lock (Gate)
            {
                if (--users == 0)
                {
                    idle = session;
                    session = null;
                }
            }

            if (idle != null) idle.Dispose();
        }
    }
}
