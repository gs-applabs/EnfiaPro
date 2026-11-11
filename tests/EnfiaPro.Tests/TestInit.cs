using System.Runtime.CompilerServices;
using EnfiaPro.Services;
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]   // στατικές ρυθμίσεις (φάκελοι βιβλιοθήκης/ζωνών/δεδομένων χρήστη) – τα τεστ τρέχουν διαδοχικά
namespace EnfiaPro.Tests;

static class TestInit
{
    /// Τα τεστ του LawWatch δεν πρέπει ποτέ να γράφουν στο πραγματικό %APPDATA%\EnfiaPro\lawwatch.json.
    [ModuleInitializer] internal static void Init() { DocLibrary.FolderOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "EnfiaProTests-sources-" + Environment.ProcessId); AppUpdateService.UpdateDirOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "EnfiaProTests-update-" + Environment.ProcessId); LawWatchService.StateFileOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "EnfiaProTests-lawwatch-" + Environment.ProcessId + ".json"); }
}
