using System.Linq;
using NUnit.Framework;
using Xandevelop.Wigwam.Ast;

namespace XanDevelop.Wigwam.Tests
{
    [TestFixture]
    public class AstArgumentPartsTests
    {
        private AstArgument Arg(string value) => new AstArgument { Value = value };

        [Test]
        public void PlainText_IsASinglePart()
        {
            var arg = Arg("hello there");
            Assert.AreEqual(1, arg.Parts.Count);
            Assert.IsFalse(arg.Parts[0].IsVariable);
        }

        [Test]
        public void VariableAtEnd_SplitsIntoTextAndVariable()
        {
            var arg = Arg("hello ${user name}");
            Assert.AreEqual(2, arg.Parts.Count);
            Assert.IsFalse(arg.Parts[0].IsVariable);
            Assert.IsTrue(arg.Parts[1].IsVariable);
            Assert.AreEqual("${user name}", arg.Parts[1].Value);
        }

        [Test]
        public void VariableInMiddle_SplitsIntoThreeParts()
        {
            var arg = Arg("hello ${user name} world");
            Assert.AreEqual(3, arg.Parts.Count);
            Assert.IsTrue(arg.Parts[1].IsVariable);
        }

        [Test]
        public void VariableAtStart_SplitsIntoVariableAndText()
        {
            var arg = Arg("${user name} hello");
            Assert.AreEqual(2, arg.Parts.Count);
            Assert.IsTrue(arg.Parts[0].IsVariable);
        }

        [Test]
        public void EscapedVariable_IsNotAVariable()
        {
            var arg = Arg("hello \\${user name}");
            Assert.IsFalse(arg.Parts.Any(x => x.IsVariable));
        }

        [Test]
        public void EmptyVariableSyntax_IsNotAVariable()
        {
            var arg = Arg("hello ${} world");
            Assert.IsFalse(arg.Parts.Any(x => x.IsVariable));
        }

        [Test]
        public void FillVariables_ReplacesKnownVariables()
        {
            var arg = Arg("hello ${user name}!");
            var filled = arg.FillVariables(new System.Collections.Generic.Dictionary<string, string> { { "user name", "Bob" } });
            Assert.AreEqual("hello Bob!", filled);
        }

        [Test]
        public void FillVariables_LeavesUnknownVariablesInPlace()
        {
            var arg = Arg("hello ${user name}");
            var filled = arg.FillVariables(new System.Collections.Generic.Dictionary<string, string>());
            Assert.AreEqual("hello ${user name}", filled);
        }
    }
}
