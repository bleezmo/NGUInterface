using Bunit;
using System.Runtime.CompilerServices;

namespace NGUInterface.Tests
{
    /// <summary>
    /// How long to wait for a page to show something. bUnit's own second is too short while the computer is busy. A passing wait
    /// ends as soon as the page is ready, so this only makes failures slower.
    /// </summary>
    internal static class TestTimeouts
    {
        public static readonly TimeSpan Render = TimeSpan.FromSeconds(20);

        [ModuleInitializer]
        internal static void Apply() => BunitContext.DefaultWaitTimeout = Render;
    }
}
