/*
 *  System.dll
 *
 *  Random: pseudo random numbers (xoshiro256**, seeded by SplitMix64). The same seed gives the same numbers; the default seed is
 *  made of the time. Not for security. A Random is not safe to use from several threads at once.
 */

////////// ////////// ////////// ////////// //////////

public class Random
{
    public Random() : this(DateTime.UtcNow.Ticks ^ ((Int64)Environment.TickCount << 20))
    {
    }

    public Random(Int32 seed) : this((Int64)seed)
    {
    }

    public Random(Int64 seed)
    {
        UInt64 x = (UInt64)seed;

        __s0 = __SplitMix(ref x);
        __s1 = __SplitMix(ref x);
        __s2 = __SplitMix(ref x);
        __s3 = __SplitMix(ref x);
    }

    // The next 64 random bits.
    public UInt64 NextUInt64()
    {
        UInt64 result = __Rotl(__s1 * 5, 7) * 9;
        UInt64 t = __s1 << 17;

        __s2 = __s2 ^ __s0;
        __s3 = __s3 ^ __s1;
        __s1 = __s1 ^ __s2;
        __s0 = __s0 ^ __s3;
        __s2 = __s2 ^ t;
        __s3 = __Rotl(__s3, 45);

        return result;
    }

    // A number from 0 to Int32.MaxValue - 1.
    public Int32 Next() => (Int32)(NextUInt64() >> 33);

    // A number from 0 to max - 1 (max must be larger than 0).
    public Int32 Next(Int32 max)
    {
        if (max <= 0)
            throw new ArgumentException();

        return (Int32)__Below((UInt64)max);
    }

    // A number from min to max - 1.
    public Int32 Next(Int32 min, Int32 max)
    {
        if (min >= max)
            throw new ArgumentException();

        return (Int32)((Int64)min + (Int64)__Below((UInt64)((Int64)max - (Int64)min)));
    }

    // A number from 0 to Int64.MaxValue - 1.
    public Int64 NextInt64() => (Int64)(NextUInt64() >> 1);

    public Int64 NextInt64(Int64 max)
    {
        if (max <= 0)
            throw new ArgumentException();

        return (Int64)__Below((UInt64)max);
    }

    public Int64 NextInt64(Int64 min, Int64 max)
    {
        if (min >= max)
            throw new ArgumentException();

        return min + (Int64)__Below((UInt64)(max - min));
    }

    // A number that is at least 0, and less than 1.
    public Double NextDouble() => (Double)(NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

    public Single NextSingle() => (Single)((Double)(NextUInt64() >> 40) * (1.0 / 16777216.0));

    public Boolean NextBoolean() => (NextUInt64() >> 63) != 0;

    // A number of the normal distribution (the mean 0, the standard deviation 1).
    public Double NextGaussian()
    {
        Double u = 1.0 - NextDouble();
        Double v = NextDouble();

        return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v);
    }

    // Fills the bytes with random ones.
    public Void NextBytes(Span<UInt8> bytes)
    {
        for (Int32 k = 0; k < bytes.Length; k++)
            bytes[k] = (UInt8)(NextUInt64() >> 56);
    }

    // A number from 0 to bound - 1 without the bias of the remainder.
    private UInt64 __Below(UInt64 bound)
    {
        // The numbers that are in the last incomplete turn of the remainder are not taken.
        UInt64 limit = (UInt64)0 - ((UInt64)0 - bound) % bound;

        UInt64 r = NextUInt64();
        while (limit != 0 && r >= limit)
            r = NextUInt64();

        return r % bound;
    }

    private static UInt64 __Rotl(UInt64 x, Int32 k) => (x << k) | (x >> (64 - k));

    private static UInt64 __SplitMix(ref UInt64 state)
    {
        state = state + (UInt64)11400714819323198485;

        UInt64 z = state;
        z = (z ^ (z >> 30)) * (UInt64)13787848793156543929;
        z = (z ^ (z >> 27)) * (UInt64)10723151780598845931;

        return z ^ (z >> 31);
    }

    private UInt64 __s0;
    private UInt64 __s1;
    private UInt64 __s2;
    private UInt64 __s3;
}
