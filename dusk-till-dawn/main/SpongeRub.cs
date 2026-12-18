using System;

// The sponge only scrubs one patch at a time: the first one under it.
public static class SpongeRub
{
    public static int PatchUnder(int count, Func<int, bool> isUnder)
    {
        for (int i = 0; i < count; i++)
        {
            if (isUnder(i))
            {
                return i;
            }
        }

        return -1;
    }
}
