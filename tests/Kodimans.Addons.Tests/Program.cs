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
    var items = Enumerable.Range(0, 5000).Select(i => Node($"a{i:D4}", i == 4999 ? [] : [Dep($"a{i + 1:D4}")])).ToArray();
    var result = AddonDependencyGraph.Analyze(items, false);
    Check(result.Edges.Count == 4999 && result.Cycles.Count == 0);
});

Test("Ungültige Eingaben und Grenzen werden abgewiesen", () =>
{
    try { AddonDependencyGraph.Analyze([Node("../bad")], false); throw new Exception("Ungültige ID akzeptiert."); } catch (ArgumentException) { }
    try { AddonDependencyGraph.Analyze(Enumerable.Repeat(Node("a"), 5001).ToArray(), false); throw new Exception("Limit ignoriert."); } catch (ArgumentOutOfRangeException) { }
    try { AddonDependencyGraph.Analyze([Node("a", Enumerable.Repeat(Dep("b"), 513).ToArray())], false); throw new Exception("Limit ignoriert."); } catch (ArgumentOutOfRangeException) { }
});

Test("Abbruch wird respektiert", () =>
{
    using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
    try { AddonDependencyGraph.Analyze([Node("a")], false, cancellation.Token); throw new Exception("Abbruch ignoriert."); } catch (OperationCanceledException) { }
});

Console.WriteLine(failures == 0 ? "Alle Add-on-Graph-Tests bestanden." : $"{failures} Test(s) fehlgeschlagen.");
return failures == 0 ? 0 : 1;
