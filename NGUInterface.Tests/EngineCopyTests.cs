using System.Runtime.CompilerServices;

namespace NGUInterface.Tests
{
    /// <summary>
    /// NGUInterface.Engine is a copy of code from the NumbersGoUpBase and NumbersGoUp repositories, and trades with it. These fail when a
    /// change to one wasn't copied to the other. They need those repositories next to this one, and check nothing without them.
    /// </summary>
    public class EngineCopyTests
    {
        private static string Repositories([CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", ".."));
        private static readonly string Engine = Path.Combine(Repositories(), "NGUInterface", "NGUInterface.Engine");

        private static HashSet<string> Files(string directory) => Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(directory, f).Replace('\\', '/')).Where(f => !f.StartsWith("bin/") && !f.StartsWith("obj/")).ToHashSet();
        // Line endings may differ between checkouts.
        private static string Text(string directory, string file) => File.ReadAllText(Path.Combine(directory, file)).ReplaceLineEndings("\n");

        [Fact]
        public void TheEnginesBase_IsTheSameAsNumbersGoUpBase()
        {
            var original = Path.Combine(Repositories(), "NumbersGoUpBase");
            if (!Directory.Exists(original)) { return; }
            var copy = Path.Combine(Engine, "Base");

            var files = Files(original);
            files.Remove("Utils/TradierPostOrder.cs"); // unused, so not copied
            Assert.Equal(files.Order(), Files(copy).Order());
            Assert.Empty(files.Where(f => Text(original, f) != Text(copy, f)));
        }

        /// <summary>The engine's other Local files are adapted, not copied.</summary>
        [Theory]
        [InlineData("LocalRunnerOptions.cs")]
        [InlineData("SqliteOffListHoldingStore.cs")]
        [InlineData("SqliteStocksContext.cs")]
        [InlineData("SqliteTickerPickStore.cs")]
        public void TheEnginesLocalFiles_AreTheSameAsTheRunners(string file)
        {
            var original = Path.Combine(Repositories(), "NumbersGoUp", "Local");
            if (!Directory.Exists(original)) { return; }

            Assert.Equal(Text(original, file), Text(Path.Combine(Engine, "Local"), file));
        }
    }
}
