using System;
using System.Collections.Generic;
using NUnit.Framework;
using RealmOfInk.Lighting;

namespace RealmOfInk.Tests
{
    public sealed class UnityLightingTests
    {
        public static IEnumerable<TestCaseData> Cases()
        {
            foreach (var item in LightingCases.All()) yield return new TestCaseData(item.Value).SetName(item.Key);
        }

        [TestCaseSource("Cases")]
        public void Algorithms(Action action) { action(); }
    }
}
