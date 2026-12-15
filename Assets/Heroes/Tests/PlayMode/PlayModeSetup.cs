using System;
using System.Text.RegularExpressions;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Keeps the menus closed for every PlayMode test in this namespace, so fight and effect tests see the bare fight.
    /// MenuShots calls HeroesApp.Init() itself. Also tolerates one piece of outside noise, see <see cref="McpNoise"/>.</summary>
    [SetUpFixture]
    public class PlayModeSetup
    {
        [OneTimeSetUp] public void MenusOff() { HeroesApp.AutoOpen = false; McpNoise.Start(); }
        [OneTimeTearDown] public void MenusOn() { HeroesApp.AutoOpen = true; McpNoise.Stop(); }
    }

    /// <summary>The third-party Unity-MCP package (com.ivanmurzak.unity.mcp) logs "TaskCanceledException: A task was canceled."
    /// from a worker thread when it cannot reach its server, and the test runner fails whichever test is running at that
    /// moment. That is timing, not our code, so every PlayMode test tolerates exactly that log and nothing else.
    ///
    /// How: this listener subscribes before any test's log scope does (scopes subscribe when each test starts), so it sees
    /// the message first. Only when the message really comes from that package does it call LogAssert.Expect for it, and
    /// the scope's own handler then logs it as expected. Any other error, including another TaskCanceledException from our
    /// code, still fails the test as before. A test never fails for a missing MCP log, since nothing is expected in
    /// advance.</summary>
    public static class McpNoise
    {
        static readonly Regex Message = new Regex(@"^TaskCanceledException: A task was canceled\.");
        static bool on;

        public static void Start()
        {
            if (on) return;
            on = true;
            Application.logMessageReceivedThreaded += OnLog;
        }

        public static void Stop()
        {
            if (!on) return;
            on = false;
            Application.logMessageReceivedThreaded -= OnLog;
        }

        /// <summary>True for the MCP package's log: the message, and a stack from its SignalR client or its own logger.
        /// Nothing in Heroes uses Microsoft.AspNetCore.</summary>
        public static bool IsMcpNoise(string message, string stack, LogType type) =>
            type == LogType.Exception && message != null && Message.IsMatch(message) && stack != null
            && (stack.Contains("IvanMurzak") || stack.Contains("Microsoft.AspNetCore.Http.Connections"));

        static void OnLog(string message, string stack, LogType type)
        {
            if (!IsMcpNoise(message, stack, type)) return;
            try { LogAssert.Expect(LogType.Exception, Message); }
            catch (InvalidOperationException) { } // between tests there is no log scope, and nothing to fail
        }
    }
}
