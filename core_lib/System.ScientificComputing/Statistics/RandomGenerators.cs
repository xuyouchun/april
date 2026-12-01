/*
 *  System.ScientificComputing.dll
 *
 *  RandomGenerator: the generators of pseudo random numbers for the simulations: the same seed gives the same numbers. Xoshiro256 (xoshiro256**, the one to use: fast, 2^256 - 1
 *  period), Pcg32 (the PCG family, 64 bits of state) and MersenneTwister (MT19937, the one that the other languages have; the same numbers for the same seed). The base
 *  class makes the numbers that the others need: uniform, integers, normal, exponential, shuffles and arrays.
 */

import System;

namespace Statistics;

using System;

////////// ////////// ////////// ////////// //////////

public abstract class RandomGenerator
{
    // The next 64 random bits.
    public abstract UInt64 NextUInt64();

    public virtual UInt32 NextUInt32() => (UInt32)(NextUInt64() >> 32);

    // A number of [0, 1): 53 random bits.
    public Double NextDouble() => (Double)(NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

    // A number of ]0, 1[ (the logarithm of it is a number).
    public Double NextDoubleOpen() => ((Double)(NextUInt64() >> 12) + 0.5) * (1.0 / 4503599627370496.0);

    public Boolean NextBoolean() => (NextUInt64() >> 63) != 0;

    // An integer of [0, max[ without a bias (the values that would make some numbers more probable are taken again).
    public Int32 NextInt(Int32 max)
    {
        if (max <= 0)
            throw new ArgumentException("the maximum must be more than 0");

        UInt64 range = (UInt64)max;
        UInt64 limit = UInt64.MaxValue - UInt64.MaxValue % range;
        UInt64 value = NextUInt64();

        while (value >= limit)
            value = NextUInt64();

        return (Int32)(value % range);
    }

    // An integer of [min, max[.
    public Int32 NextInt(Int32 min, Int32 max)
    {
        if (max <= min)
            throw new ArgumentException("the maximum must be more than the minimum");

        return min + NextInt(max - min);
    }

    // A number of the normal distribution (the mean 0, the deviation 1): the polar method of Marsaglia (it makes two numbers, the second one is kept).
    public Double NextNormal()
    {
        if (__hasSpare)
        {
            __hasSpare = false;
            return __spare;
        }

        Double u, v, s;
        do
        {
            u = NextDouble() * 2 - 1;
            v = NextDouble() * 2 - 1;
            s = u * u + v * v;
        }
        while (s >= 1 || s == 0);

        Double scale = Math.Sqrt(-2 * Math.Log(s) / s);
        __spare = v * scale;
        __hasSpare = true;
        return u * scale;
    }

    // A number of the exponential distribution with the rate 1 (the mean 1).
    public Double NextExponential() => -Math.Log(NextDoubleOpen());

    // The items are put in a random order (the algorithm of Fisher and Yates).
    public Void Shuffle<T>(T[] items)
    {
        for (Int32 i = items.Length - 1; i > 0; i--)
        {
            Int32 j = NextInt(i + 1);
            T swap = items[i];
            items[i] = items[j];
            items[j] = swap;
        }
    }

    // An array of the shape that has uniform numbers of [0, 1).
    public NDArray<Double> Uniform(params Int32[] shape)
    {
        NDArray<Double> result = new NDArray<Double>(shape);
        NDArray<Double> flat = result.Reshape(result.Length);

        for (Int32 k = 0; k < flat.Length; k++)
            flat[k] = NextDouble();

        return result;
    }

    // An array of the shape that has numbers of the normal distribution (mean 0, deviation 1).
    public NDArray<Double> Normal(params Int32[] shape)
    {
        NDArray<Double> result = new NDArray<Double>(shape);
        NDArray<Double> flat = result.Reshape(result.Length);

        for (Int32 k = 0; k < flat.Length; k++)
            flat[k] = NextNormal();

        return result;
    }

    // The state is made of a seed: each number that is given is the next one of the generator of Vigna (SplitMix64), so seeds that are near make states that are far.
    protected static UInt64 SplitMix64(ref UInt64 state)
    {
        state += (UInt64)11400714819323198485;
        UInt64 z = state;
        z = (z ^ (z >> 30)) * (UInt64)13787848793156543929;
        z = (z ^ (z >> 27)) * (UInt64)10723151780598845931;
        return z ^ (z >> 31);
    }

    private Double __spare;
    private Boolean __hasSpare;
}

////////// ////////// ////////// ////////// //////////

// xoshiro256**: four words of state.
public sealed class Xoshiro256 : RandomGenerator
{
    public Xoshiro256(UInt64 seed)
    {
        UInt64 state = seed;
        __s0 = SplitMix64(ref state);
        __s1 = SplitMix64(ref state);
        __s2 = SplitMix64(ref state);
        __s3 = SplitMix64(ref state);
    }

    // A seed that is made of the clock: the numbers are not the same in two runs.
    public Xoshiro256() : this((UInt64)DateTime.UtcNow.Ticks ^ ((UInt64)Environment.TickCount << 20))
    {
    }

    public override UInt64 NextUInt64()
    {
        UInt64 result = Numerics.BitOperations.RotateLeft(__s1 * (UInt64)5, 7) * (UInt64)9;
        UInt64 t = __s1 << 17;

        __s2 ^= __s0;
        __s3 ^= __s1;
        __s1 ^= __s2;
        __s0 ^= __s3;
        __s2 ^= t;
        __s3 = Numerics.BitOperations.RotateLeft(__s3, 45);

        return result;
    }

    private UInt64 __s0;
    private UInt64 __s1;
    private UInt64 __s2;
    private UInt64 __s3;
}

////////// ////////// ////////// ////////// //////////

// PCG32 (PCG-XSH-RR): 32 bits at each step, two steps make the 64 bits of NextUInt64. A stream (the second number) makes another sequence from the same seed.
public sealed class Pcg32 : RandomGenerator
{
    public Pcg32(UInt64 seed, UInt64 stream)
    {
        __state = 0;
        __increment = (stream << 1) | 1;
        Next32();
        __state += seed;
        Next32();
    }

    public Pcg32(UInt64 seed) : this(seed, 54)
    {
    }

    // The next 32 bits.
    public UInt32 Next32()
    {
        UInt64 old = __state;
        __state = old * 6364136223846793005 + __increment;

        UInt32 shifted = (UInt32)(((old >> 18) ^ old) >> 27);
        Int32 rotation = (Int32)(old >> 59);

        return (UInt32)((shifted >> rotation) | (shifted << ((32 - rotation) & 31)));
    }

    public override UInt32 NextUInt32() => Next32();

    public override UInt64 NextUInt64()
    {
        UInt64 high = Next32();
        return (high << 32) | Next32();
    }

    private UInt64 __state;
    private UInt64 __increment;
}

////////// ////////// ////////// ////////// //////////

// MT19937: the Mersenne Twister of 32 bits (the period is 2^19937 - 1); for the same seed it makes the numbers that the standard libraries of the other languages make.
public sealed class MersenneTwister : RandomGenerator
{
    public MersenneTwister(UInt32 seed)
    {
        __state = new UInt32[624];
        __state[0] = seed;

        for (Int32 i = 1; i < 624; i++)
            __state[i] = (UInt32)1812433253 * (__state[i - 1] ^ (__state[i - 1] >> 30)) + (UInt32)i;

        __index = 624;
    }

    public MersenneTwister() : this((UInt32)(DateTime.UtcNow.Ticks & (UInt64)4294967295))
    {
    }

    // The next 32 bits.
    public UInt32 Next32()
    {
        if (__index >= 624)
            __Twist();

        UInt32 y = __state[__index++];
        y ^= y >> 11;
        y ^= (y << 7) & (UInt32)2636928640;
        y ^= (y << 15) & (UInt32)4022730752;
        y ^= y >> 18;
        return y;
    }

    public override UInt32 NextUInt32() => Next32();

    public override UInt64 NextUInt64()
    {
        UInt64 high = Next32();
        return (high << 32) | Next32();
    }

    private Void __Twist()
    {
        for (Int32 i = 0; i < 624; i++)
        {
            UInt32 y = (__state[i] & (UInt32)2147483648) | (__state[(i + 1) % 624] & (UInt32)2147483647);
            UInt32 next = (UInt32)(__state[(i + 397) % 624] ^ (y >> 1));

            if ((y & 1) != 0)
                next ^= (UInt32)2567483615;

            __state[i] = next;
        }

        __index = 0;
    }

    private UInt32[] __state;
    private Int32 __index;
}
