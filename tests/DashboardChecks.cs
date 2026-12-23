using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using OldWinAI;

// Run on the preview STA with no network, real clients or visible windows.
internal sealed class DashboardChecks : IClientSource
{
    readonly Installed before = new Installed(new Version(1, 0));
    readonly Installed after = new Installed(new Version(2, 0));
    readonly ReleaseInfo latest = new ReleaseInfo(new Version(2, 0));
    readonly ManualResetEventSlim release = new ManualResetEventSlim();
    volatile bool entered;
    public string ProductPage => "https://example.org/";
    public Installed Local(ClientSpec client) => before;
    public Task<ReleaseInfo> Check(HttpClient http, ClientSpec client, CancellationToken token) => Task.FromResult(latest);
    public Task<Installed> Install(HttpClient http, ClientSpec client, ReleaseInfo target, bool clean, Action<int> report, CancellationToken token)
    {
        if (client.Key == "bad") throw new InvalidDataException("SHA-256");
        report(90);
        return Task.FromResult(after);
    }
    public void Launch(ClientSpec client, Installed local)
    {
        entered = local == after;
        release.Wait(10000);
    }

    internal static void Run()
    {
        var source = new DashboardChecks();
        var window = new Dashboard(new Settings { Language = 1 });
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(window.Dispatcher));
        try
        {
            foreach (var key in new[] { "bad", "slow" })
            {
                var spec = new ClientSpec(key, key, key, Catalog.All[0].Icon, source);
                var card = new Dashboard.Card(window, spec) { local = source.before, remote = source.latest };
                window.Cards.Add(card);
                card.Render();
                if (window.Cards.Count == 1 && window.updateAll.Visibility != Visibility.Collapsed)
                    throw new Exception("No batch action for a single client");
            }
            var bad = window.Cards[0];
            var slow = window.Cards[1];
            if (window.updateAll.Visibility != Visibility.Visible || !bad.CanUpdate || !slow.CanUpdate) throw new Exception("Batch eligibility");
            foreach (var other in new Installed[] { null, source.after, new Installed(new Version(3, 0)) })
            {
                slow.local = other;
                slow.Render();
                if (window.updateAll.Visibility != Visibility.Collapsed) throw new Exception("Partial batch");
            }
            slow.local = source.before;
            slow.remote = null;
            slow.Render();
            if (window.updateAll.Visibility != Visibility.Collapsed) throw new Exception("Unknown version");
            slow.remote = source.latest;
            slow.Render();
            if (window.updateAll.Visibility != Visibility.Visible) throw new Exception("Both ready");
            bad.StartUpdate();
            slow.StartUpdate();
            if (!bad.BlocksClose || !slow.BlocksClose || window.updateAll.Visibility != Visibility.Collapsed) throw new Exception("Busy state");
            var frame = new DispatcherFrame();
            var deadline = DateTime.UtcNow.AddSeconds(5);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
            timer.Tick += (_, e) => { if ((!bad.Busy && source.entered) || DateTime.UtcNow >= deadline) frame.Continue = false; };
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            if (bad.Busy || !bad.status.Text.Contains("SHA-256") || !bad.CanUpdate ||
                !source.entered || !slow.Busy || slow.BlocksClose) throw new Exception("Failure or launch blocks exit");
            bool closed = false;
            window.Closed += (_, e) => closed = true;
            window.Close();
            if (!closed) throw new Exception("Window did not close");
            Console.WriteLine("PASS batch eligibility, digest failure, close during pending launch");
        }
        finally
        {
            source.release.Set();
            SynchronizationContext.SetSynchronizationContext(context);
        }
    }
}
