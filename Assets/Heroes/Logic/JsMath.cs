// Number helpers that behave exactly like the JavaScript ones in heroes.html, so a seed gives the same fight in both.
// PowInt replaces Math.pow for the whole-number powers the rules use: the platform pow can differ in the last bit,
// and a last-bit difference in boss damage can change a whole fight. Plain + - * / are IEEE doubles in both languages.
using System;

namespace Heroes.Logic
{
    public static class JsMath
    {
        // JS Math.round: halves round up (toward +infinity), unlike C#'s banker's rounding.
        public static double Round(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return x;
            double f = Math.Floor(x);
            return x - f >= 0.5 ? f + 1 : f;
        }

        // JS `x | 0` for the non-negative values the rules use (array picks from rnd() * n).
        public static int Trunc(double x) => (int)x;

        // x to a whole power n >= 0, correctly rounded: square-and-multiply in double-double (about 104 bits), then one
        // rounding. V8's Math.pow agrees with this on the boss growth factors (tested in Tools/parity), while .NET's
        // Math.Pow and fdlibm both differ from V8 in the last bit now and then. Only plain IEEE + - * are used, so it
        // gives the same bits on every platform.
        public static double PowInt(double x, int n)
        {
            if (n < 0) return 1.0 / PowInt(x, -n);
            double rh = 1, rl = 0, bh = x, bl = 0;
            while (n > 0)
            {
                if ((n & 1) != 0) Mul(rh, rl, bh, bl, out rh, out rl);
                n >>= 1;
                if (n > 0) Mul(bh, bl, bh, bl, out bh, out bl);
            }
            return rh + rl;
        }

        static void Split(double a, out double hi, out double lo) { double t = 134217729.0 * a; hi = t - (t - a); lo = a - hi; }
        static void TwoProd(double a, double b, out double p, out double e)
        {
            p = a * b; Split(a, out double ah, out double al); Split(b, out double bh, out double bl);
            e = ((ah * bh - p) + ah * bl + al * bh) + al * bl;
        }
        static void Mul(double ah, double al, double bh, double bl, out double h, out double l)
        {
            TwoProd(ah, bh, out double p, out double e);
            e += ah * bl + al * bh;
            h = p + e; l = e - (h - p);
        }
    }
}
