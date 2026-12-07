using Kodimans.Core.Addons;

var failures = 0;
void Test(string name, Action action)
{
    try { action(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
void Check(bool value) { if (!value) throw new Exception("Assertion failed."); }
AddonGraphNode Node(string id, params AddonGraphDependency[] deps) => new(id, deps);
AddonGraphDependency Dep(string id, bool optional = false) => new(id, optional);

Test("Vorhandene und nicht im Inventar gefundene Abhängigkeiten getrennt", () =>
{
    var result = AddonDependencyGraph.Analyze([Node("a", Dep("b"), Dep("xbmc.python"), Dep("optional", true)), Node("b")], true);
    Check(result.InventoryPartial && result.Edges.Count == 3 && result.Cycles.Count == 0);
    Check(result.Edges.Single(e => e.TargetId == "b").State == AddonReferenceState.PresentInInventory);
    Check(result.Edges.Single(e => e.TargetId == "xbmc.python").State == AddonReferenceState.NotInInventory);
    Check(result.Edges.Single(e => e.TargetId == "optional").Optional);
});

Test("Doppelte IDs bleiben mehrdeutig und erzeugen keine geratenen Kanten", () =>
{
    var result = AddonDependencyGraph.Analyze([Node("x", Dep("a")), Node("a", Dep("x")), Node("a")], false);
    Check(result.DuplicateIds.SequenceEqual(["a"]) && result.Edges.Count == 1);
    Check(result.Edges[0].State == AddonReferenceState.AmbiguousId && result.Cycles.Count == 0);
});

Test("Zyklen, Selbstreferenz und optionale Kanten terminieren deterministisch", () =>
{
    var result = AddonDependencyGraph.Analyze([Node("z", Dep("z")), Node("b", Dep("a", true)), Node("a", Dep("b")), Node("tail", Dep("a"))], false);
    Check(result.Cycles.Count == 2 && result.Cycles[0].SequenceEqual(["a", "b"]) && result.Cycles[1].SequenceEqual(["z"]));
    Check(result.Edges.Single(e => e.SourceId == "b").Optional);
});

Test("Tiefe Kette erfordert keine rekursive Traversierung", () =>
{
    var items = Enumerable.Range(0, 2000).Select(i => Node($"a{i:D4}", i == 1999 ? [] : [Dep($"a{i + 1:D4}")])).ToArray();
    var result = AddonDependencyGraph.Analyze(items, false);
    Check(result.Edges.Count == 1999 && result.Cycles.Count == 0);
});

Test("Ungültige Eingaben und Grenzen werden abgewiesen", () =>
{
    try { AddonDependencyGraph.Analyze([Node("../bad")], false); throw new Exception("Ungültige ID akzeptiert."); } catch (ArgumentException) { }
    try { AddonDependencyGraph.Analyze(Enumerable.Repeat(Node("a"), 2001).ToArray(), false); throw new Exception("Limit ignoriert."); } catch (ArgumentOutOfRangeException) { }
    try { AddonDependencyGraph.Analyze([Node("a", Enumerable.Repeat(Dep("b"), 513).ToArray())], false); throw new Exception("Limit ignoriert."); } catch (ArgumentOutOfRangeException) { }
});

Test("Abbruch wird respektiert", () =>
{
    using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
    try { AddonDependencyGraph.Analyze([Node("a")], false, cancellation.Token); throw new Exception("Abbruch ignoriert."); } catch (OperationCanceledException) { }
});

Test("Kodi Mindestversionen: numerisch und unterschiedliche Komponentenlänge", () =>
{
    Check(AddonMinimumVersion.Compare("2.2.10", "2.2.9") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("2.2.9", "2.3.0") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("1.01", "1.1") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("1.0", "1.0.0") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("1.0.0", "1.0") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("0.0", "0.00") == AddonMinimumVersionState.AtLeastMinimum);
});

Test("Kodi Mindestversionen: Suffixe, Epoche und Revision", () =>
{
    Check(AddonMinimumVersion.Compare("1.2~beta", "1.2") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("1.2", "1.2~beta") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("1.2~beta2", "1.2~beta1") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("1.2~", "1.2") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("1:1.0", "2.0") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("1.0", "1:0.0") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("1.0-2", "1.0-1") == AddonMinimumVersionState.AtLeastMinimum);
    Check(AddonMinimumVersion.Compare("1.0", "1.0-1") == AddonMinimumVersionState.BelowMinimum);
    Check(AddonMinimumVersion.Compare("0.1.0~beta3+git010cab3", "0.1.0~beta3") == AddonMinimumVersionState.AtLeastMinimum);
});


Test("Ungültige oder nicht abbildbare Kodi-Versionen bleiben unbekannt", () =>
{
    foreach (var version in new string?[] { null, "", " 1.2", "1.2 ", "\u0661.\u0662", "1.2,3", "1.2 beta", "1a:2.0", "1.0-x-y", new string('9', 129) })
    {
        Check(AddonMinimumVersion.Compare(version, "1.2") == AddonMinimumVersionState.Unknown);
        Check(AddonMinimumVersion.Compare("1.2", version) == AddonMinimumVersionState.Unknown);
    }
});

Console.WriteLine(failures == 0 ? "Alle Add-on-Graph-Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
