// Net10Compat: reproduces the .NET 10 results of the floating-point <-> decimal conversions and of
// Math.Round(double, int[, MidpointRounding]), which .NET 11 changed to be correctly rounded.
//
// Ported from dotnet/runtime release/10.0:
//   src/libraries/System.Private.CoreLib/src/System/Decimal.DecCalc.cs  (VarDecFromR8, VarDecFromR4, VarR8FromDec, VarR4FromDec)
//   src/libraries/System.Private.CoreLib/src/System/Math.cs             (Round(double, int, MidpointRounding))
// The arithmetic is the same sequence of IEEE double operations, so the result does not depend on the runtime
// it runs on. Equivalence is checked by Net10CompatCheck (--verify on both runtimes), not assumed.
//
// Licensed to the .NET Foundation under one or more agreements (MIT), as the original source.

using System.Runtime.CompilerServices;

namespace Dotnet11Bench.Compat;

public static class Net10Compat
{
    private const int DecScaleMax = 28;
    private const int MaxRoundingDigits = 15;
    private const double DoubleRoundLimit = 1e16d;

    private static ReadOnlySpan<uint> UInt32Powers10 =>
    [
        1, 10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000, 1000000000
    ];

    // 10^1 .. 10^19 (index 0 is 10^1), as in DecCalc.UInt64Powers10
    private static ReadOnlySpan<ulong> UInt64Powers10 =>
    [
        10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000, 1000000000,
        10000000000, 100000000000, 1000000000000, 10000000000000, 100000000000000,
        1000000000000000, 10000000000000000, 100000000000000000, 1000000000000000000,
        10000000000000000000,
    ];

    private static ReadOnlySpan<double> DoublePowers10 =>
    [
        1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9,
        1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19,
        1e20, 1e21, 1e22, 1e23, 1e24, 1e25, 1e26, 1e27, 1e28, 1e29,
        1e30, 1e31, 1e32, 1e33, 1e34, 1e35, 1e36, 1e37, 1e38, 1e39,
        1e40, 1e41, 1e42, 1e43, 1e44, 1e45, 1e46, 1e47, 1e48, 1e49,
        1e50, 1e51, 1e52, 1e53, 1e54, 1e55, 1e56, 1e57, 1e58, 1e59,
        1e60, 1e61, 1e62, 1e63, 1e64, 1e65, 1e66, 1e67, 1e68, 1e69,
        1e70, 1e71, 1e72, 1e73, 1e74, 1e75, 1e76, 1e77, 1e78, 1e79,
        1e80
    ];

    private static ReadOnlySpan<double> RoundPower10Double =>
    [
        1E0, 1E1, 1E2, 1E3, 1E4, 1E5, 1E6, 1E7, 1E8,
        1E9, 1E10, 1E11, 1E12, 1E13, 1E14, 1E15
    ];

    /// <summary>.NET 10 <c>(decimal)value</c> / <c>Convert.ToDecimal(double)</c> / <c>new decimal(double)</c>.</summary>
    public static decimal ToDecimal(double value)
    {
        const uint DblBias = 1022;
        int exp = (int)(((uint)(BitConverter.DoubleToUInt64Bits(value) >> 52) & 0x7FFu) - DblBias);
        if (exp < -94)
            return default;
        if (exp > 96)
            ThrowOverflow();

        bool negative = false;
        if (value < 0)
        {
            value = -value;
            negative = true;
        }

        // Round the input to a 15-digit integer (the old "a double has 15 digits" assumption).
        double dbl = value;
        int power = 14 - ((exp * 19728) >> 16);
        if (power >= 0)
        {
            if (power > DecScaleMax)
                power = DecScaleMax;
            dbl *= DoublePowers10[power];
        }
        else
        {
            if (power != -1 || dbl >= 1E15)
                dbl /= DoublePowers10[-power];
            else
                power = 0;
        }

        if (dbl < 1E14 && power < DecScaleMax)
        {
            dbl *= 10;
            power++;
        }

        // .NET 10 uses ROUNDSD (SSE4.1) or an equivalent ties-to-even sequence; Math.Round(double) is ties-to-even
        // and its implementation is unchanged in .NET 11.
        ulong mant = (ulong)(long)Math.Round(dbl);
        if (mant == 0)
            return default;

        uint lo, mid, hi;
        int scale;
        if (power < 0)
        {
            power = -power;
            if (power < 10)
            {
                uint pow10 = UInt32Powers10[power];
                ulong low64 = Math.BigMul((uint)mant, pow10);
                ulong hi64 = Math.BigMul((uint)(mant >> 32), pow10);
                lo = (uint)low64;
                hi64 += low64 >> 32;
                mid = (uint)hi64;
                hi64 >>= 32;
                hi = (uint)hi64;
            }
            else
            {
                ulong high = Math.BigMul(mant, UInt64Powers10[power - 1], out ulong low);
                if (high > uint.MaxValue)
                    ThrowOverflow();
                lo = (uint)low;
                mid = (uint)(low >> 32);
                hi = (uint)high;
            }
            scale = 0;
        }
        else
        {
            // Factor out powers of 10 to reduce the scale (at most 14).
            int lmax = power;
            if (lmax > 14)
                lmax = 14;

            if ((byte)mant == 0 && lmax >= 8)
            {
                const uint den = 100000000;
                ulong div = mant / den;
                if ((uint)mant == (uint)(div * den))
                {
                    mant = div;
                    power -= 8;
                    lmax -= 8;
                }
            }

            if (((uint)mant & 0xF) == 0 && lmax >= 4)
            {
                const uint den = 10000;
                ulong div = mant / den;
                if ((uint)mant == (uint)(div * den))
                {
                    mant = div;
                    power -= 4;
                    lmax -= 4;
                }
            }

            if (((uint)mant & 3) == 0 && lmax >= 2)
            {
                const uint den = 100;
                ulong div = mant / den;
                if ((uint)mant == (uint)(div * den))
                {
                    mant = div;
                    power -= 2;
                    lmax -= 2;
                }
            }

            if (((uint)mant & 1) == 0 && lmax >= 1)
            {
                const uint den = 10;
                ulong div = mant / den;
                if ((uint)mant == (uint)(div * den))
                {
                    mant = div;
                    power--;
                }
            }

            lo = (uint)mant;
            mid = (uint)(mant >> 32);
            hi = 0;
            scale = power;
        }

        return new decimal((int)lo, (int)mid, (int)hi, negative, (byte)scale);
    }

    /// <summary>.NET 10 <c>(decimal)value</c> / <c>Convert.ToDecimal(float)</c> / <c>new decimal(float)</c>.</summary>
    public static decimal ToDecimal(float value)
    {
        const uint SngBias = 126;
        int exp = (int)((uint)(byte)(BitConverter.SingleToUInt32Bits(value) >> 23) - SngBias);
        if (exp < -94)
            return default;
        if (exp > 96)
            ThrowOverflow();

        bool negative = false;
        if (value < 0)
        {
            value = -value;
            negative = true;
        }

        // Round the input to a 7-digit integer.
        double dbl = value;
        int power = 6 - ((exp * 19728) >> 16);
        if (power >= 0)
        {
            if (power > DecScaleMax)
                power = DecScaleMax;
            dbl *= DoublePowers10[power];
        }
        else
        {
            if (power != -1 || dbl >= 1E7)
                dbl /= DoublePowers10[-power];
            else
                power = 0;
        }

        if (dbl < 1E6 && power < DecScaleMax)
        {
            dbl *= 10;
            power++;
        }

        uint mant = (uint)(int)Math.Round(dbl);
        if (mant == 0)
            return default;

        uint lo, mid, hi;
        int scale;
        if (power < 0)
        {
            power = -power;
            if (power < 10)
            {
                ulong low64 = Math.BigMul(mant, UInt32Powers10[power]);
                lo = (uint)low64;
                mid = (uint)(low64 >> 32);
                hi = 0;
            }
            else if (power > 18)
            {
                ulong low64 = Math.BigMul(mant, UInt32Powers10[power - 18]);
                ulong high = Math.BigMul(low64, 1000000000000000000UL, out ulong low);
                if (high > uint.MaxValue)
                    ThrowOverflow();
                lo = (uint)low;
                mid = (uint)(low >> 32);
                hi = (uint)high;
            }
            else
            {
                ulong low64 = Math.BigMul(mant, UInt32Powers10[power - 9]);
                ulong hi64 = Math.BigMul(1000000000UL, low64, out low64);
                lo = (uint)low64;
                mid = (uint)(low64 >> 32);
                hi = (uint)hi64;
            }
            scale = 0;
        }
        else
        {
            int lmax = power;
            if (lmax > 6)
                lmax = 6;

            if ((mant & 0xF) == 0 && lmax >= 4)
            {
                (uint div, uint rem) = Math.DivRem(mant, 10000);
                if (rem == 0)
                {
                    mant = div;
                    power -= 4;
                    lmax -= 4;
                }
            }

            if ((mant & 3) == 0 && lmax >= 2)
            {
                (uint div, uint rem) = Math.DivRem(mant, 100);
                if (rem == 0)
                {
                    mant = div;
                    power -= 2;
                    lmax -= 2;
                }
            }

            if ((mant & 1) == 0 && lmax >= 1)
            {
                (uint div, uint rem) = Math.DivRem(mant, 10);
                if (rem == 0)
                {
                    mant = div;
                    power--;
                }
            }

            lo = mant;
            mid = 0;
            hi = 0;
            scale = power;
        }

        return new decimal((int)lo, (int)mid, (int)hi, negative, (byte)scale);
    }

    /// <summary>.NET 10 <c>(double)value</c> / <c>Convert.ToDouble(decimal)</c> / <c>decimal.ToDouble</c>.</summary>
    public static double ToDouble(decimal value)
    {
        // Value of 2^64 as oleaut32 defined it (ds2to64).
        const double ds2to64 = 1.8446744073709552e+019;

        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);
        ulong low64 = (uint)bits[0] | ((ulong)(uint)bits[1] << 32);
        uint high = (uint)bits[2];
        int scale = (bits[3] >> 16) & 0xFF;

        double dbl = ((double)low64 + (double)high * ds2to64) / DoublePowers10[scale];
        if (bits[3] < 0)
            dbl = -dbl;
        return dbl;
    }

    /// <summary>.NET 10 <c>(float)value</c> / <c>Convert.ToSingle(decimal)</c>: via the .NET 10 double.</summary>
    public static float ToSingle(decimal value) => (float)ToDouble(value);

    /// <summary>.NET 10 <c>Math.Round(value, digits)</c> (ToEven).</summary>
    public static double Round(double value, int digits) => Round(value, digits, MidpointRounding.ToEven);

    /// <summary>.NET 10 <c>Math.Round(value, digits, mode)</c>: scale by 10^digits, round to integer, scale back.</summary>
    public static double Round(double value, int digits, MidpointRounding mode)
    {
        if ((uint)digits > MaxRoundingDigits)
            ThrowDigits();

        if (Math.Abs(value) < DoubleRoundLimit)
        {
            double power10 = RoundPower10Double[digits];
            // Math.Round(double, MidpointRounding) (round to an integer) is byte-identical in .NET 10 and .NET 11.
            value = Math.Round(value * power10, mode) / power10;
        }

        return value;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowOverflow() =>
        throw new OverflowException("Value was either too large or too small for a Decimal.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowDigits() =>
        throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 15, inclusive.");
}
