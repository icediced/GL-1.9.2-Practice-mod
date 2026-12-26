using System.Collections.Generic;

namespace GrannyPractice
{
    internal sealed class KeyMaker
    {
        readonly Dictionary<string, int> used = new Dictionary<string, int>();

        internal string Make(string parentKey, string name)
        {
            string k = parentKey + "/" + name;
            int n;
            used.TryGetValue(k, out n);
            used[k] = n + 1;
            return k + "#" + n;
        }
    }
}
