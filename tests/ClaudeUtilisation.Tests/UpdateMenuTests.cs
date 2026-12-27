using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using BinaryRulez;
using Xunit;

namespace BinaryRulez.Tests
{
    /// <summary>Same file as UpdateMenu.cs in every app: found, clicked or kept for later, withdrawn.</summary>
    public class UpdateMenuTests
    {
        private static readonly Version Current = new Version(1, 0, 0, 0), Next = new Version(1, 1, 0);

        private sealed class Bench : IDisposable
        {
            public readonly NotifyIcon Tray = new NotifyIcon();
            public readonly ContextMenuStrip Menu = new ContextMenuStrip();
            public readonly UpdateMenu Updates;
            public Func<AppUpdate> Latest = () => null;
            public volatile int Installs;

            public Bench()
            {
                Updates = new UpdateMenu(Tray, "App", Current, () => Latest(), () => false);
                Updates.AddTo(Menu.Items);
            }

            public ToolStripItem Install => Menu.Items[0];
            public ToolStripItem Check => Menu.Items[1];
            public AppUpdate Update(Version version) => new AppUpdate(version, () => Installs++);

            /// <summary>Clicks, then waits for the notification that follows.</summary>
            public void Click(ToolStripItem item, string expected)
            {
                item.PerformClick();
                WaitFor(() => Updates.LastNotification?.Contains(expected) == true && (Check.Enabled || Installs > 0), expected);
            }

            public void WaitFor(Func<bool> condition, string what)
            {
                var clock = Stopwatch.StartNew();
                while (!condition())
                {
                    Assert.True(clock.ElapsedMilliseconds < 10000, "Timeout: " + what + ". Last notification: " + Updates.LastNotification);
                    Application.DoEvents();
                    Thread.Sleep(5);
                }
            }

            public void Dispose()
            {
                Tray.Dispose();
                Menu.Dispose();
                Updates.Dispose();
            }
        }

        private static void Run(Action<Bench> test)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                try { using (var bench = new Bench()) test(bench); }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw new Exception(failure.Message, failure);
        }

        [Fact]
        public void Nothing_newer() => Run(b =>
        {
            Assert.False(b.Install.Available);
            b.Click(b.Check, "already the latest version (1.0.0)");
            Assert.False(b.Install.Available);
        });

        [Fact]
        public void A_click_on_the_notification_installs() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            b.Updates.ClickNotification();
            b.WaitFor(() => b.Installs == 1, "installed");
        });

        [Fact]
        public void The_menu_installs_later_and_can_still_check() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            Assert.True(b.Install.Available);
            Assert.Equal("Install update 1.1.0", b.Install.Text);
            Assert.True(b.Check.Available && b.Check.Enabled);

            b.Updates.Notify("App", "Something else");
            b.Updates.ClickNotification();
            Assert.False(b.Updates.Installing); // that click was not for the update

            b.Click(b.Install, "Downloading");
            b.WaitFor(() => b.Installs == 1, "installed");
        });

        [Fact]
        public void A_withdrawn_update_says_so_and_leaves_the_menu() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            b.Latest = () => null;
            b.Click(b.Install, "Update 1.1.0 no longer exists.");
            Assert.False(b.Install.Available);
            Assert.True(b.Check.Enabled);
            Assert.Equal(0, b.Installs);
        });

        [Fact]
        public void A_missing_file_counts_as_withdrawn() => Run(b =>
        {
            using (var server = new HttpListener())
            {
                string address = "http://localhost:" + new Random().Next(20000, 60000) + "/";
                server.Prefixes.Add(address);
                server.Start();
                server.BeginGetContext(r =>
                {
                    var context = server.EndGetContext(r);
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                }, null);
                b.Latest = () => new AppUpdate(Next, () => { using (var client = new WebClient()) client.DownloadString(address); });
                b.Click(b.Check, "Click here to install it");
                b.Click(b.Install, "Update 1.1.0 no longer exists.");
                Assert.False(b.Install.Available);
            }
        });

        [Fact]
        public void A_failure_keeps_the_update_in_the_menu() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            b.Latest = () => throw new IOException("no network");
            b.Click(b.Install, "The update failed: no network");
            Assert.True(b.Install.Available && b.Install.Enabled);
        });

        [Fact]
        public void Installs_the_newest_version() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            Version installed = null;
            b.Latest = () => new AppUpdate(new Version(1, 2, 0), () => { installed = new Version(1, 2, 0); b.Installs++; });
            b.Click(b.Install, "Downloading");
            b.WaitFor(() => b.Installs == 1, "installed");
            Assert.Equal(new Version(1, 2, 0), installed);
        });

        [Fact]
        public void An_automatic_check_announces_once() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            var search = b.Updates.Search(false);
            b.WaitFor(() => search.IsCompleted, "search");
            Assert.Contains("App 1.1.0 is available", b.Updates.LastNotification);
            b.Updates.Notify("App", "Something else");
            search = b.Updates.Search(false);
            b.WaitFor(() => search.IsCompleted, "search");
            Assert.Contains("Something else", b.Updates.LastNotification);
            Assert.True(b.Install.Available);
        });

        [Fact]
        public void An_obstacle_is_explained() => Run(b =>
        {
            b.Latest = () => b.Update(Next);
            b.Click(b.Check, "Click here to install it");
            b.Updates.Obstacle = () => "Busy";
            b.Click(b.Install, "Busy");
            Assert.Equal(0, b.Installs);
            Assert.True(b.Install.Enabled);
        });
    }
}
