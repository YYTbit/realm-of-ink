using System;
using System.Collections.Generic;
using System.Numerics;
using RealmOfInk.Lighting;

namespace RealmOfInk.Tests
{
    // The standalone runner and Unity EditMode tests execute these same cases.
    public static class LightingCases
    {
        private static readonly Vector3 Ambient = new Vector3(0.1f, 0.1f, 0.1f);
        private static readonly Vector3 Diffuse = new Vector3(0.8f, 0.6f, 0.4f);
        private static readonly Vector3 Specular = new Vector3(0.5f, 0.5f, 0.5f);

        public static IEnumerable<KeyValuePair<string, Action>> All()
        {
            yield return Case("head_on_sums_ambient_diffuse_specular", () =>
            {
                // n = l = v = +Z: N·L = 1 and N·H = 1, so the specular term is the
                // full Specular color regardless of shininess (1^s = 1). The result
                // is the exact sum of the three terms.
                Vector3 r = PhongMath.Evaluate(
                    new Vector3(0, 0, 1), new Vector3(0, 0, 1), new Vector3(0, 0, 1),
                    Ambient, Diffuse, Specular, 48f);
                Near(r, Ambient + Diffuse + Specular);
            });

            yield return Case("grazing_unlit_side_is_ambient_only", () =>
            {
                // Light perpendicular to the normal: N·L = 0, so diffuse is zero and
                // the N·L > 0 gate suppresses specular; only ambient remains.
                Vector3 r = PhongMath.Evaluate(
                    new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, 0, 1),
                    Ambient, Diffuse, Specular, 48f);
                Near(r, Ambient);
            });

            yield return Case("specular_exponent_matches_pow", () =>
            {
                // Light at 45°: N·H = cos(22.5°) ≈ 0.92388. At shininess 2 the
                // specular term is that value squared.
                Vector3 light = Vector3.Normalize(new Vector3(1, 0, 1));
                Vector3 r = PhongMath.Evaluate(
                    new Vector3(0, 0, 1), light, new Vector3(0, 0, 1),
                    Vector3.Zero, Vector3.Zero, Specular, 2f);
                float ndoth = 0.92388f;
                Near(r, Specular * (ndoth * ndoth), 0.001f);
            });

            yield return Case("half_vector_opposite_view_skips_specular", () =>
            {
                // Light exactly opposite the view (l = -v) leaves the Blinn-Phong
                // half vector undefined; specular is skipped rather than NaN.
                Vector3 r = PhongMath.Evaluate(
                    new Vector3(0, 0, 1), new Vector3(0, 0, -1), new Vector3(0, 0, 1),
                    Ambient, Diffuse, Specular, 48f);
                Near(r, Ambient);
            });

            yield return Case("zero_normal_throws", () => Throws(() => PhongMath.Evaluate(
                Vector3.Zero, new Vector3(0, 0, 1), new Vector3(0, 0, 1),
                Ambient, Diffuse, Specular, 48f)));

            yield return Case("zero_toLight_throws", () => Throws(() => PhongMath.Evaluate(
                new Vector3(0, 0, 1), Vector3.Zero, new Vector3(0, 0, 1),
                Ambient, Diffuse, Specular, 48f)));

            yield return Case("zero_toView_throws", () => Throws(() => PhongMath.Evaluate(
                new Vector3(0, 0, 1), new Vector3(0, 0, 1), Vector3.Zero,
                Ambient, Diffuse, Specular, 48f)));

            yield return Case("shininess_zero_throws", () => Throws(() => PhongMath.Evaluate(
                new Vector3(0, 0, 1), new Vector3(0, 0, 1), new Vector3(0, 0, 1),
                Ambient, Diffuse, Specular, 0f)));

            yield return Case("shininess_negative_throws", () => Throws(() => PhongMath.Evaluate(
                new Vector3(0, 0, 1), new Vector3(0, 0, 1), new Vector3(0, 0, 1),
                Ambient, Diffuse, Specular, -1f)));
        }

        private static KeyValuePair<string, Action> Case(string name, Action action)
            => new KeyValuePair<string, Action>(name, action);

        public static void True(bool condition)
        { if (!condition) throw new InvalidOperationException("Assertion failed."); }

        public static void Near(Vector3 actual, Vector3 expected, float tolerance = 0.0001f)
        {
            if (!Finite(actual) || !Finite(expected) ||
                Math.Abs(actual.X - expected.X) > tolerance ||
                Math.Abs(actual.Y - expected.Y) > tolerance ||
                Math.Abs(actual.Z - expected.Z) > tolerance)
                throw new InvalidOperationException("Expected " + expected + ", actual " + actual);
        }

        private static void Throws(Action action)
        {
            try { action(); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException("Expected an argument exception.");
        }

        private static bool Finite(Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X) &&
                !float.IsNaN(v.Y) && !float.IsInfinity(v.Y) &&
                !float.IsNaN(v.Z) && !float.IsInfinity(v.Z);
        }
    }
}
