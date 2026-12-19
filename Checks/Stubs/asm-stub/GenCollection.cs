using System.Collections.Generic;
using System.Linq;

namespace Verse
{
    // The game's collection helpers that win over LINQ in files with "using Verse": same meaning, through LINQ.
    public static class GenCollection
    {
        public static bool Any<T>(this List<T> list, Predicate<T> predicate) => list.Exists(predicate);
        public static bool Any<T>(this List<T> list) => list.Count > 0;
        public static bool Any<T>(this HashSet<T> list) => list.Count > 0;
        public static bool Empty<T>(this List<T> list) => list.Count == 0;
        public static bool Empty<T>(this Queue<T> queue) => queue.Count == 0;
        public static int Count<T>(this List<T> list, Predicate<T> predicate) => list.FindAll(predicate).Count;
        public static T FirstOrDefault<T>(this List<T> list, Predicate<T> predicate) => list.Find(predicate);
        public static void RemoveAll<T>(this List<T> list, Func<T, int, bool> predicate) => list.RemoveAll(predicate);
        public static void RemoveWhere<T>(this IList<T> list, Func<T, bool> predicate)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (predicate(list[i]))
                {
                    list.RemoveAt(i);
                }
            }
        }
        public static bool EnumerableNullOrEmpty<T>(this IEnumerable<T> enumerable) => enumerable == null || !enumerable.Any();
        public static int FirstIndexOf<T>(this IEnumerable<T> enumerable, Func<T, bool> predicate)
        {
            int i = 0;
            foreach (var item in enumerable)
            {
                if (predicate(item))
                {
                    return i;
                }
                i++;
            }
            return -1;
        }
        public static IEnumerable<T> Concat<T>(this IEnumerable<T> lhs, T rhs)
        {
            foreach (var item in lhs)
            {
                yield return item;
            }
            yield return rhs;
        }
        // Vanilla's additions into a set: each element once.
        public static void AddRange<T>(this HashSet<T> hashSet, IEnumerable<T> enumerable)
        {
            foreach (var item in enumerable)
            {
                hashSet.Add(item);
            }
        }
        public static void AddRange<T>(this HashSet<T> set, List<T> list)
        {
            foreach (var item in list)
            {
                set.Add(item);
            }
        }
        public static void AddRange<T>(this HashSet<T> set, HashSet<T> other)
        {
            foreach (var item in other)
            {
                set.Add(item);
            }
        }
        // Vanilla's orderings by a key, as it sorts: an unstable sort by the key's CompareTo.
        public static void SortBy<T, TSortBy>(this List<T> list, Func<T, TSortBy> selector) where TSortBy : IComparable<TSortBy> =>
            list.Sort((a, b) => selector(a).CompareTo(selector(b)));
        public static void SortByDescending<T, TSortByDescending>(this List<T> list, Func<T, TSortByDescending> selector) where TSortByDescending : IComparable<TSortByDescending> =>
            list.Sort((a, b) => selector(b).CompareTo(selector(a)));
    }
}
