namespace Recall.Domain;

/// <summary>
/// Two tag types: structures (what the data is: Array, Tree, Graph…) and techniques (how you solve it:
/// Dynamic programming, Sliding window…). LeetCode's flat topic tags are mapped onto these.
/// </summary>
public static class Tags
{
    public static readonly IReadOnlyList<string> Structures = new[]
    {
        "Array", "String", "Hash table", "Matrix", "Linked list", "Stack", "Queue", "Heap",
        "Tree", "Binary search tree", "Graph", "Trie", "Union find", "Segment / Fenwick tree", "Ordered set",
    };

    public static readonly IReadOnlyList<string> Techniques = new[]
    {
        "Dynamic programming", "Recursion", "DFS", "BFS", "Backtracking", "Binary search", "Two pointers",
        "Sliding window", "Prefix sum", "Greedy", "Sorting", "Monotonic stack", "Topological sort",
        "Graph algorithms", "Divide and conquer", "Bit manipulation", "Math", "Simulation", "Counting",
        "String matching", "Design", "Line sweep", "Game theory",
    };

    private static (bool IsStructure, string Name) S(string n) => (true, n);
    private static (bool IsStructure, string Name) T(string n) => (false, n);

    /// <summary>LeetCode topic tag name → our tag(s). Unknown tags are kept as techniques.</summary>
    public static readonly IReadOnlyDictionary<string, (bool IsStructure, string Name)[]> LeetCodeMap =
        new Dictionary<string, (bool, string)[]>
        {
            ["Array"] = new[] { S("Array") },
            ["String"] = new[] { S("String") },
            ["Hash Table"] = new[] { S("Hash table") },
            ["Matrix"] = new[] { S("Matrix") },
            ["Linked List"] = new[] { S("Linked list") },
            ["Doubly-Linked List"] = new[] { S("Linked list") },
            ["Stack"] = new[] { S("Stack") },
            ["Queue"] = new[] { S("Queue") },
            ["Heap (Priority Queue)"] = new[] { S("Heap") },
            ["Tree"] = new[] { S("Tree") },
            ["Binary Tree"] = new[] { S("Tree") },
            ["Binary Search Tree"] = new[] { S("Binary search tree") },
            ["Graph"] = new[] { S("Graph") },
            ["Trie"] = new[] { S("Trie") },
            ["Union Find"] = new[] { S("Union find") },
            ["Segment Tree"] = new[] { S("Segment / Fenwick tree") },
            ["Binary Indexed Tree"] = new[] { S("Segment / Fenwick tree") },
            ["Ordered Set"] = new[] { S("Ordered set") },
            ["Dynamic Programming"] = new[] { T("Dynamic programming") },
            ["Memoization"] = new[] { T("Dynamic programming") },
            ["Recursion"] = new[] { T("Recursion") },
            ["Depth-First Search"] = new[] { T("DFS") },
            ["Breadth-First Search"] = new[] { T("BFS") },
            ["Backtracking"] = new[] { T("Backtracking") },
            ["Binary Search"] = new[] { T("Binary search") },
            ["Two Pointers"] = new[] { T("Two pointers") },
            ["Sliding Window"] = new[] { T("Sliding window") },
            ["Prefix Sum"] = new[] { T("Prefix sum") },
            ["Greedy"] = new[] { T("Greedy") },
            ["Sorting"] = new[] { T("Sorting") },
            ["Merge Sort"] = new[] { T("Sorting") },
            ["Counting Sort"] = new[] { T("Sorting") },
            ["Bucket Sort"] = new[] { T("Sorting") },
            ["Radix Sort"] = new[] { T("Sorting") },
            ["Quickselect"] = new[] { T("Sorting") },
            ["Monotonic Stack"] = new[] { S("Stack"), T("Monotonic stack") },
            ["Monotonic Queue"] = new[] { S("Queue"), T("Monotonic stack") },
            ["Topological Sort"] = new[] { T("Topological sort") },
            ["Shortest Path"] = new[] { T("Graph algorithms") },
            ["Minimum Spanning Tree"] = new[] { T("Graph algorithms") },
            ["Strongly Connected Component"] = new[] { T("Graph algorithms") },
            ["Eulerian Circuit"] = new[] { T("Graph algorithms") },
            ["Biconnected Component"] = new[] { T("Graph algorithms") },
            ["Divide and Conquer"] = new[] { T("Divide and conquer") },
            ["Bit Manipulation"] = new[] { T("Bit manipulation") },
            ["Bitmask"] = new[] { T("Bit manipulation") },
            ["Math"] = new[] { T("Math") },
            ["Number Theory"] = new[] { T("Math") },
            ["Combinatorics"] = new[] { T("Math") },
            ["Geometry"] = new[] { T("Math") },
            ["Probability and Statistics"] = new[] { T("Math") },
            ["Simulation"] = new[] { T("Simulation") },
            ["Counting"] = new[] { T("Counting") },
            ["Enumeration"] = new[] { T("Counting") },
            ["String Matching"] = new[] { T("String matching") },
            ["Rolling Hash"] = new[] { T("String matching") },
            ["Hash Function"] = new[] { T("String matching") },
            ["Suffix Array"] = new[] { T("String matching") },
            ["Design"] = new[] { T("Design") },
            ["Data Stream"] = new[] { T("Design") },
            ["Iterator"] = new[] { T("Design") },
            ["Line Sweep"] = new[] { T("Line sweep") },
            ["Game Theory"] = new[] { T("Game theory") },
        };

    /// <summary>Splits LeetCode's topic tags into our structures and techniques, without duplicates.</summary>
    public static (List<string> Structures, List<string> Techniques) MapLeetCode(IEnumerable<string> lcTags)
    {
        var structures = new List<string>();
        var techniques = new List<string>();
        foreach (var tag in lcTags)
        {
            var mapped = LeetCodeMap.TryGetValue(tag, out var m) ? m : new[] { T(tag) };
            foreach (var (isStructure, name) in mapped)
            {
                var list = isStructure ? structures : techniques;
                if (!list.Contains(name)) list.Add(name);
            }
        }
        return (structures, techniques);
    }

    /// <summary>Uses the suggested spelling when the typed tag matches one, ignoring case.</summary>
    public static string Normalize(string tag, IEnumerable<string> suggestions)
    {
        var t = tag.Trim().TrimEnd(',');
        return suggestions.FirstOrDefault(s => string.Equals(s, t, StringComparison.OrdinalIgnoreCase)) ?? t;
    }
}
