using System.Text.RegularExpressions;

namespace Kodimans.Core.Addons;

/// <summary>Manifest metadata only. Presence does not establish enablement or compatibility.</summary>
public sealed record AddonGraphDependency(string Id, bool Optional);
public sealed record AddonGraphNode(string Id, IReadOnlyList<AddonGraphDependency> Dependencies);
public enum AddonReferenceState { PresentInInventory, NotInInventory, AmbiguousId }
public sealed record AddonGraphEdge(string SourceId, string TargetId, bool Optional, AddonReferenceState State);
public sealed record AddonDependencyGraphResult(bool InventoryPartial, IReadOnlyList<string> DuplicateIds,
    IReadOnlyList<AddonGraphEdge> Edges, IReadOnlyList<IReadOnlyList<string>> Cycles);

/// <summary>
/// Builds a bounded graph from supplied inventory only. An absent ID may be a system add-on,
/// an unexamined entry, or genuinely missing; this result does not establish which. Edges do
/// not establish activation, compatible versions, Kodi API availability, or repair options.
/// Cycles include optional edges and are strongly connected components, not enumerations of paths.
/// </summary>
public static class AddonDependencyGraph
{
    public const int MaximumNodes = 5000;
    public const int MaximumEdges = 100_000;
    public const int MaximumDependenciesPerNode = 512;
    private static readonly Regex IdPattern = new(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,255}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static AddonDependencyGraphResult Analyze(IReadOnlyList<AddonGraphNode> nodes,
        bool inventoryPartial, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        cancellationToken.ThrowIfCancellationRequested();
        if (nodes.Count > MaximumNodes) throw new ArgumentOutOfRangeException(nameof(nodes));
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var edgeCount = 0;
        foreach (var node in nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (node is null || !ValidId(node.Id) || node.Dependencies is null)
                throw new ArgumentException("Ungültiger Add-on-Eintrag.", nameof(nodes));
            if (node.Dependencies.Count > MaximumDependenciesPerNode ||
                node.Dependencies.Count > MaximumEdges - edgeCount)
                throw new ArgumentOutOfRangeException(nameof(nodes), "Abhängigkeitslimit überschritten.");
            edgeCount += node.Dependencies.Count;
            foreach (var dependency in node.Dependencies)
                if (dependency is null || !ValidId(dependency.Id))
                    throw new ArgumentException("Ungültige Abhängigkeits-ID.", nameof(nodes));
            counts.TryGetValue(node.Id, out var count);
            counts[node.Id] = count + 1;
        }

        var duplicates = counts.Where(x => x.Value > 1).Select(x => x.Key).Order(StringComparer.Ordinal).ToArray();
        var unique = nodes.Where(n => counts[n.Id] == 1).OrderBy(n => n.Id, StringComparer.Ordinal).ToArray();
        var edges = new List<AddonGraphEdge>();
        var outgoing = unique.ToDictionary(x => x.Id, _ => new List<string>(), StringComparer.Ordinal);
        var incoming = unique.ToDictionary(x => x.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var node in unique)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var dependency in node.Dependencies.OrderBy(d => d.Id, StringComparer.Ordinal).ThenBy(d => d.Optional))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var state = !counts.TryGetValue(dependency.Id, out var count) ? AddonReferenceState.NotInInventory
                    : count > 1 ? AddonReferenceState.AmbiguousId : AddonReferenceState.PresentInInventory;
                edges.Add(new(node.Id, dependency.Id, dependency.Optional, state));
                if (state != AddonReferenceState.PresentInInventory) continue;
                outgoing[node.Id].Add(dependency.Id);
                incoming[dependency.Id].Add(node.Id);
            }
        }

        // Iterative Kosaraju traversal: depth is bounded by the inventory, not the call stack.
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var finished = new List<string>(unique.Length);
        foreach (var node in unique)
        {
            if (!visited.Add(node.Id)) continue;
            var pending = new Stack<(string Id, int Next)>();
            pending.Push((node.Id, 0));
            while (pending.TryPop(out var frame))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var neighbours = outgoing[frame.Id];
                if (frame.Next == neighbours.Count) { finished.Add(frame.Id); continue; }
                pending.Push((frame.Id, frame.Next + 1));
                var target = neighbours[frame.Next];
                if (visited.Add(target)) pending.Push((target, 0));
            }
        }

        visited.Clear();
        var cycles = new List<IReadOnlyList<string>>();
        for (var i = finished.Count - 1; i >= 0; i--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!visited.Add(finished[i])) continue;
            var component = new List<string>();
            var pending = new Stack<string>();
            pending.Push(finished[i]);
            while (pending.TryPop(out var current))
            {
                cancellationToken.ThrowIfCancellationRequested();
                component.Add(current);
                foreach (var previous in incoming[current])
                    if (visited.Add(previous)) pending.Push(previous);
            }
            if (component.Count > 1 || outgoing[component[0]].Contains(component[0], StringComparer.Ordinal))
                cycles.Add(Array.AsReadOnly(component.Order(StringComparer.Ordinal).ToArray()));
        }
        cycles.Sort((a, b) => StringComparer.Ordinal.Compare(a[0], b[0]));
        return new(inventoryPartial, Array.AsReadOnly(duplicates), edges.AsReadOnly(), cycles.AsReadOnly());
    }

    private static bool ValidId(string? id) => id is not null && IdPattern.IsMatch(id);
}
