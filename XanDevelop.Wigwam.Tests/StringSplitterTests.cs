using NUnit.Framework;
using Xandevelop.Wigwam.Compiler.Extensions;

namespace XanDevelop.Wigwam.Tests
{
    [TestFixture]
    public class StringSplitterTests
    {
        private static readonly char[] Separators = { '=', ':' };

        [TestCase("abc", new[] { "abc" })]
        [TestCase("abc=def", new[] { "abc", "def" })]
        [TestCase("abc\\=def=ghi", new[] { "abc=def", "ghi" })]
        [TestCase("abc\\\\=def", new[] { "abc\\", "def" })]
        [TestCase("abc:def", new[] { "abc", "def" })]
        [TestCase("abc\\:def:ghi", new[] { "abc:def", "ghi" })]
        [TestCase("abc\\\\:def", new[] { "abc\\", "def" })]
        public void SplitWithEscape_SplitsOnUnescapedSeparators(string input, string[] expected)
        {
            Assert.AreEqual(expected, input.SplitWithEscape(Separators));
        }

        [TestCase("abc=def=xyz", new[] { "abc", "def=xyz" })]
        [TestCase("abc=def:xyz", new[] { "abc", "def:xyz" })]
        [TestCase("abc\\=def=ghi:q", new[] { "abc=def", "ghi:q" })]
        [TestCase("abc\\\\=def:q:q", new[] { "abc\\", "def:q:q" })]
        [TestCase("abc:def:q:q", new[] { "abc", "def:q:q" })]
        [TestCase("abc\\:def:ghi:q=q", new[] { "abc:def", "ghi:q=q" })]
        [TestCase("abc", new[] { "abc" })]
        public void SplitWithEscape_WithCount2_OnlySplitsOnce(string input, string[] expected)
        {
            Assert.AreEqual(expected, input.SplitWithEscape(Separators, 2));
        }

        [Test]
        public void Split2_ReturnsBothParts()
        {
            var (part0, part1) = "name=value".Split2(':', '=');
            Assert.AreEqual("name", part0);
            Assert.AreEqual("value", part1);
        }

        [Test]
        public void Split2_NoSeparator_SecondPartIsNull()
        {
            var (part0, part1) = "just a value".Split2(':', '=');
            Assert.AreEqual("just a value", part0);
            Assert.IsNull(part1);
        }
    }
}
