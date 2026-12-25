using System.Windows.Controls;
using System.IO;
using PhrexNet.Core;
namespace PhrexNet;
public partial class MainWindow : System.Windows.Window
{
    private static readonly string[] Modules = ["Command Center", "Network Discovery", "Device Intelligence", "Port Scanner", "Network Topology", "Firewall Intelligence", "Vulnerability Lab", "Remote Access Center", "Packet Analyzer", "Network Monitoring", "DNS Intelligence", "DHCP Intelligence", "Active Directory", "Wireless Lab", "SNMP Explorer", "IP Address Management", "Configuration Manager", "Asset Management", "Reporting Center", "Network AI"];
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodePhrex", "PhrexNet");
    private static readonly string AuditPath = Path.Combine(DataDirectory, "audit.jsonl");
    private static readonly string SnapshotPath = Path.Combine(DataDirectory, "fixture-inventory.json");
    private readonly LocalAudit audit = new(AuditPath);
    private static ServiceEvidence[] BuiltInFixtures() => [
        new(System.Net.IPAddress.Parse("192.0.2.2"), 443, "tcp"),
        new(System.Net.IPAddress.Parse("192.0.2.3"), 53, "udp")
    ];
    private string RecordAudit(AuditOperation operation, AuditOutcome outcome)
    {
        try { audit.Record(operation, outcome); return ""; }
        catch (Exception) { return "\nLocal audit write failed. Check storage permissions."; }
    }
    public MainWindow()
    {
        InitializeComponent();
        Navigation.ItemsSource = Modules;
        Navigation.SelectedIndex = 0;
    }
    private void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (Navigation.SelectedItem is not string module || PageTitle is null || PageDescription is null) return;
        AdapterPanel.Visibility = module == "Network Discovery" ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        ScopePanel.Visibility = AdapterPanel.Visibility;
        ScopeEdited(sender, e: null);
        PageTitle.Text = module;
        PageDescription.Text = module == "Command Center"
            ? "Welcome to the local-first infrastructure workspace. Configure an authorized scope before future discovery operations."
            : module == "Network Discovery" ? "Read local adapter configuration without sending probes. Active discovery is not yet available." : $"{module} is planned. Its operational capabilities are not implemented in this preview.";
    }
    private void ScopeEdited(object sender, TextChangedEventArgs? e)
    {
        if (ScopeConfirmed is not null) ScopeConfirmed.IsChecked = false;
        if (FixtureResults is not null) FixtureResults.Text = "";
        if (SnapshotStatus is not null) SnapshotStatus.Text = "";
        if (ScopeResults is not null) ScopeResults.Text = "";
    }
    private void ReadFixtures(object sender, System.Windows.RoutedEventArgs e)
    {
        FixtureResults.Text = "";
        try
        {
            var rows = FixtureServiceInventory.ReadAudited(audit, ScopeCidr.Text,
                ScopeExclusions.Text, ScopeConfirmed.IsChecked == true, BuiltInFixtures());
            ShowFixtureRows(rows, "Synthetic lab evidence only");
        }
        catch (ArgumentException ex) { FixtureResults.Text = ex.Message; }
        catch (InvalidOperationException ex) { FixtureResults.Text = ex.Message; }
        catch (Exception) { FixtureResults.Text = "Fixture inventory unavailable. Check local audit storage."; }
        finally { ScopeConfirmed.IsChecked = false; }
    }
    private void ShowFixtureRows(IReadOnlyList<ServiceEvidence> rows, string label)
    {
        var devices = DeviceSummaries.Build(rows);
        FixtureResults.Text = $"{label}: {devices.Count} addresses, {rows.Count} rows\n" +
            string.Join("\n\n", devices.Select(device => $"{device.Address}\n" +
                string.Join("\n", device.Services.Select(row => $"  {row.Port}/{row.Transport} — {DeviceEvidence.Describe(row)}"))));
    }

    // The UI uses one application-controlled filename, not a file picker or arbitrary path.
    // Conservative preflight, not protection against concurrent filesystem replacement.
    private static void RequireLocalSnapshotStorage()
    {
        if (!Path.IsPathFullyQualified(DataDirectory) ||
            !Path.IsPathFullyQualified(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)))
            throw new InvalidOperationException("Local application data is unavailable.");
        var root = Path.GetPathRoot(Path.GetFullPath(DataDirectory))!;
        if (root.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType != DriveType.Fixed)
            throw new InvalidOperationException("Snapshot storage requires a fixed local drive.");

        static void RejectReparse(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Redirected snapshot storage is not supported.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        for (DirectoryInfo? folder = new(Path.GetFullPath(DataDirectory)); folder is not null; folder = folder.Parent)
            RejectReparse(folder.FullName);
        RejectReparse(SnapshotPath);
        RejectReparse(AuditPath);
    }

    private void SaveSnapshot(object sender, System.Windows.RoutedEventArgs e) => UseSnapshot(save: true);
    private void LoadSnapshot(object sender, System.Windows.RoutedEventArgs e) => UseSnapshot(save: false);

    private void UseSnapshot(bool save)
    {
        FixtureResults.Text = "";
        SnapshotStatus.Text = "";
        try
        {
            var confirmed = ScopeConfirmed.IsChecked == true;
            ScopePreview.Build(ScopeCidr.Text, ScopeExclusions.Text, confirmed);
            RequireLocalSnapshotStorage();
            if (save)
            {
                if (System.Windows.MessageBox.Show(this,
                    "Replace the local snapshot with the built-in fixtures allowed by this scope?",
                    "Save fixture snapshot", System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No)
                    != System.Windows.MessageBoxResult.Yes)
                {
                    SnapshotStatus.Text = "Save cancelled.";
                    return;
                }
                FixtureSnapshotWorkflow.Save(audit, SnapshotPath, ScopeCidr.Text,
                    ScopeExclusions.Text, confirmed, BuiltInFixtures());
                SnapshotStatus.Text = "Local fixture snapshot saved and audited.";
            }
            else
            {
                var rows = FixtureSnapshotWorkflow.Load(audit, SnapshotPath, ScopeCidr.Text,
                    ScopeExclusions.Text, confirmed);
                ShowFixtureRows(rows, "Unverified snapshot fixture rows (not discovery)");
                SnapshotStatus.Text = "Snapshot loaded, scope revalidated and audit recorded.";
            }
        }
        catch (SnapshotAuditCompletionException)
        {
            SnapshotStatus.Text = save ? "Snapshot was written, but completion audit failed. Check local audit storage."
                : "Snapshot was read, but completion audit failed; results not displayed.";
        }
        catch (ArgumentException) { SnapshotStatus.Text = "Invalid scope or fixture snapshot."; }
        catch (InvalidOperationException) { SnapshotStatus.Text = "Confirm a valid scope and use a fixed, non-redirected local data directory."; }
        catch (Exception) { SnapshotStatus.Text = "Snapshot unavailable. Check local snapshot and audit storage."; }
        finally { ScopeConfirmed.IsChecked = false; }
    }

    private void CompareSnapshot(object sender, System.Windows.RoutedEventArgs e)
    {
        FixtureResults.Text = "";
        SnapshotStatus.Text = "";
        try
        {
            var confirmed = ScopeConfirmed.IsChecked == true;
            ScopePreview.Build(ScopeCidr.Text, ScopeExclusions.Text, confirmed);
            RequireLocalSnapshotStorage();
            var comparison = FixtureSnapshotWorkflow.Compare(audit, SnapshotPath, ScopeCidr.Text,
                ScopeExclusions.Text, confirmed, BuiltInFixtures());
            static string Section(string label, IReadOnlyList<ServiceEvidence> rows)
            {
                const int limit = 50;
                return $"{label} ({rows.Count})\n" +
                    string.Join("\n", rows.Take(limit).Select(r => $"  {r.Address} · {r.Port}/{r.Transport}")) +
                    (rows.Count > limit ? $"\n  Showing first {limit} rows." : "");
            }
            FixtureResults.Text = "Fixture rows only — not observed network changes. Both sets were filtered by the current scope.\n\n" +
                Section("Only in built-in fixtures", comparison.OnlyInBaseline) + "\n\n" +
                Section("Only in local snapshot", comparison.OnlyInSnapshot) + "\n\n" +
                Section("Shared rows", comparison.Shared);
            SnapshotStatus.Text = "Read-only comparison complete; audit recorded. No snapshot changes.";
        }
        catch (SnapshotAuditCompletionException)
        {
            SnapshotStatus.Text = "Comparison was computed, but completion audit failed; results not displayed.";
        }
        catch (ArgumentException) { SnapshotStatus.Text = "Invalid scope or fixture snapshot."; }
        catch (InvalidOperationException) { SnapshotStatus.Text = "Confirm a valid scope and use a fixed, non-redirected local data directory."; }
        catch (Exception) { SnapshotStatus.Text = "Comparison unavailable. Check local snapshot and audit storage."; }
        finally { ScopeConfirmed.IsChecked = false; }
    }

    private void PreviewScope(object sender, System.Windows.RoutedEventArgs e)
    {
        ScopeResults.Text = "";
        var outcome = AuditOutcome.Failed;
        try
        {
            var targets = ScopePreview.Build(ScopeCidr.Text, ScopeExclusions.Text, ScopeConfirmed.IsChecked == true);
            ScopeResults.Text = $"{targets.Count} planned targets (offline preview only)\n" + string.Join(", ", targets);
            outcome = AuditOutcome.Completed;
        }
        catch (ArgumentException ex) { ScopeResults.Text = ex.Message; outcome = AuditOutcome.Rejected; }
        catch (InvalidOperationException ex) { ScopeResults.Text = ex.Message; outcome = AuditOutcome.Rejected; }
        finally { ScopeConfirmed.IsChecked = false; ScopeResults.Text += RecordAudit(AuditOperation.ScopePreview, outcome); }
    }
    private async void RefreshAdapters(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        button.IsEnabled = false;
        var outcome = AuditOutcome.Failed;
        AdapterResults.Text = "Reading local configuration...";
        try
        {
            var rows = await Task.Run(() => new AdapterInventory(new LocalAdapterSource()).Read());
            AdapterResults.Text = rows.Count == 0 ? "No adapters reported." : string.Join("\n\n", rows.Select(AdapterInventory.Describe));
            outcome = AuditOutcome.Completed;
        }
        catch (Exception) { AdapterResults.Text = "Local adapter configuration could not be read. Retry or check OS permissions."; }
        finally { button.IsEnabled = true; AdapterResults.Text += RecordAudit(AuditOperation.AdapterInventory, outcome); }
    }
}
