namespace FlexibleManufacturing;

public static class TechnologyCalculator
{
    public static StudyResult Calculate(StudyInput input, CancellationToken token = default)
    {
        Validate(input);
        var r = new StudyResult { Input = input, Operations = input.Routes.SelectMany(x => x).Distinct().ToArray() };
        int n = input.Routes.Length, p = r.Operations.Length;
        r.Incidence = input.Routes.Select(route => r.Operations.Select(op => route.Contains(op) ? 1 : 0).ToArray()).ToArray();
        r.Differences = Matrix(n, n); r.Similarity = Matrix(n, n);
        for (int i = 0; i < n; i++)
        {
            token.ThrowIfCancellationRequested();
            for (int j = 0; j < n; j++)
            {
                int diff = r.Incidence[i].Zip(r.Incidence[j]).Count(pair => pair.First != pair.Second);
                r.Differences[i][j] = diff; r.Similarity[i][j] = p - diff;
            }
        }
        var active = Enumerable.Range(0, n).ToList();
        while (active.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            if (active.Count == 1) { r.PrimaryGroups.Add(new([active[0]], p)); break; }
            int best = -1, a = 0, b = 0;
            foreach (int i in active)
                foreach (int j in active)
                    if (i < j && r.Similarity[i][j] > best) { best = r.Similarity[i][j]; a = i; b = j; }
            var members = new HashSet<int> { a, b }; var queue = new Queue<int>(members);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int other in active)
                    if (r.Similarity[current][other] == best && members.Add(other)) queue.Enqueue(other);
            }
            r.PrimaryGroups.Add(new(members.Order().ToArray(), best));
            active.RemoveAll(members.Contains);
        }
        var groups = r.PrimaryGroups.Select(g => g.Members.ToList())
            .OrderByDescending(g => g.SelectMany(i => input.Routes[i]).Distinct().Count()).ToList();
        HashSet<string> Ops(List<int> group) => group.SelectMany(i => input.Routes[i]).ToHashSet();
        for (int i = 0; i < groups.Count; i++)
            for (int j = i + 1; j < groups.Count; j++)
                if (Ops(groups[j]).IsSubsetOf(Ops(groups[i])))
                {
                    r.Refinement.Add($"Група {Ids(groups[j])} поглинається групою {Ids(groups[i])}.");
                    groups[i].AddRange(groups[j]); groups.RemoveAt(j--);
                }
        for (int i = 0; i < groups.Count; i++)
            for (int j = i + 1; j < groups.Count; j++)
                foreach (int item in groups[j].ToArray())
                    if (input.Routes[item].All(Ops(groups[i]).Contains))
                    {
                        r.Refinement.Add($"ОВ {item + 1} переходить із {Ids(groups[j])} до {Ids(groups[i])}.");
                        groups[j].Remove(item); groups[i].Add(item);
                    }
        if (input.Groups.Length > 0)
        {
            groups = input.Groups.Select(g => g.Select(i => i - 1).ToList()).ToList();
            r.Refinement.Add("Для наступних етапів використано групи, задані користувачем.");
        }
        r.Groups = groups.Where(g => g.Count > 0).Select(g => BuildGroup(input.Routes, g.Order().ToArray(), input.ModuleLimit, token)).ToList();
        var all = r.Groups.SelectMany((g, index) => g.Modules.Select(m => (Group: index + 1, Ops: m)))
            .OrderBy(x => x.Ops.Length).ToList();
        var kept = new List<string[]>();
        foreach (var m in all)
        {
            int container = all.FindIndex(x => x.Ops.Length > m.Ops.Length && m.Ops.All(x.Ops.Contains));
            bool duplicate = kept.Any(x => x.Length == m.Ops.Length && m.Ops.All(x.Contains));
            string decision = container >= 0 ? $"Входить у рядок {container + 1}" : duplicate ? "Повтор залишеного модуля" : "Залишається";
            r.Ranking.Add(new(m.Group, m.Ops, decision));
            if (container < 0 && !duplicate) kept.Add(m.Ops.ToArray());
        }
        // Для інших наборів можливі часткові перетини. Зберігаємо правило попередньої програми.
        var assigned = new HashSet<string>();
        foreach (int i in Enumerable.Range(0, kept.Count).OrderByDescending(i => kept[i].Length))
        {
            var before = kept[i]; kept[i] = before.Where(assigned.Add).ToArray();
            if (before.Length != kept[i].Length) r.Refinement.Add($"Перетин ГВМ: {{{string.Join(' ', before)}}} → {{{string.Join(' ', kept[i])}}}.");
        }
        r.Modules = kept.Where(x => x.Length > 0).ToArray();
        var moduleOf = r.Modules.SelectMany((m, i) => m.Select(op => (op, i))).ToDictionary(x => x.op, x => x.i);
        r.ModuleRoutes = input.Routes.Select(route => Collapse(route.Select(op => moduleOf[op]))).ToArray();
        r.Frequencies = Matrix(r.Modules.Length, r.Modules.Length);
        foreach (var route in r.ModuleRoutes)
            for (int k = 1; k < route.Length; k++) r.Frequencies[route[k - 1]][route[k]]++;
        r.Adjacency = r.Frequencies.Select(row => row.Select(v => v > 0 ? 1 : 0).ToArray()).ToArray();
        BuildOrders(r, token);
        return r;
    }

    public static void Validate(StudyInput input)
    {
        if (input.Routes is null || input.Routes.Length == 0 || input.Routes.Any(r => r is null || r.Length == 0 || r.Any(string.IsNullOrWhiteSpace)))
            throw new ArgumentException("Кожен об’єкт має містити непорожній маршрут операцій.");
        if (input.ModuleLimit < 1) throw new ArgumentException("Межа кількості операцій у ГВМ має бути додатною.");
        if (input.Groups is null) input.Groups = [];
        if (input.Groups.Length > 0)
        {
            int[] ids = input.Groups.SelectMany(g => g ?? []).ToArray();
            if (input.Groups.Any(g => g is null || g.Length == 0) || ids.Length != input.Routes.Length || !ids.Order().SequenceEqual(Enumerable.Range(1, input.Routes.Length)))
                throw new ArgumentException("У заданих групах кожен номер ОВ від 1 до кількості маршрутів має траплятися рівно один раз.");
        }
    }

    static TechnologyGroup BuildGroup(string[][] routes, int[] members, int limit, CancellationToken token)
    {
        var g = new TechnologyGroup { Members = members };
        var ops = new List<string>(); var links = new HashSet<(string, string)>();
        foreach (int item in members)
        {
            var newOps = new List<string>(); var newLinks = new List<string>();
            foreach (string op in routes[item]) if (!ops.Contains(op)) { ops.Add(op); newOps.Add(op); }
            for (int k = 1; k < routes[item].Length; k++)
            {
                var pair = (routes[item][k - 1], routes[item][k]);
                if (pair.Item1 != pair.Item2 && links.Add(pair)) newLinks.Add(pair.Item1 + " → " + pair.Item2);
            }
            g.Steps.Add(new(item + 1, newOps.ToArray(), newLinks.ToArray()));
        }
        g.Operations = ops.ToArray();
        g.Links = links.Select(e => new Link(ops.IndexOf(e.Item1), ops.IndexOf(e.Item2))).ToList();
        int[] vertices = Enumerable.Range(0, ops.Count).ToArray();
        g.Components = Components(vertices, g.Links, token);
        var modules = new List<int[]>();
        void Split(int[] nodes)
        {
            foreach (var c in Components(nodes, g.Links, token).Where(c => c.Length > 1))
            {
                if (c.Length <= limit) { modules.Add(c); continue; }
                int[]? best = null; int bestEdges = -1;
                foreach (var cycle in Cycles(c, g.Links, limit, token))
                {
                    int edges = g.Links.Count(e => cycle.Contains(e.From) && cycle.Contains(e.To));
                    if (best is null || cycle.Length > best.Length || (cycle.Length == best.Length && edges > bestEdges)) { best = cycle; bestEdges = edges; }
                }
                if (best is null) continue;
                modules.Add(c.Where(best.Contains).ToArray()); Split(c.Except(best).ToArray());
            }
        }
        Split(vertices);
        foreach (int v in vertices) if (!modules.Any(m => m.Contains(v))) modules.Add([v]);
        g.Modules = modules.Select(m => m.Select(i => ops[i]).ToArray()).ToList();
        return g;
    }

    public static List<int[]> Components(int[] nodes, List<Link> links, CancellationToken token = default)
    {
        var allowed = nodes.ToHashSet(); var reach = new Dictionary<int, HashSet<int>>();
        var neighbours = nodes.ToDictionary(v => v, v => links.Where(e => e.From == v && allowed.Contains(e.To)).Select(e => e.To).ToArray());
        foreach (int v in nodes)
        {
            token.ThrowIfCancellationRequested();
            var seen = new HashSet<int> { v }; var stack = new Stack<int>(); stack.Push(v);
            while (stack.Count > 0) foreach (int w in neighbours[stack.Pop()]) if (seen.Add(w)) stack.Push(w);
            reach[v] = seen;
        }
        var result = new List<int[]>(); var done = new HashSet<int>();
        foreach (int v in nodes)
            if (!done.Contains(v))
            {
                int[] c = nodes.Where(w => reach[v].Contains(w) && reach[w].Contains(v)).ToArray();
                result.Add(c); done.UnionWith(c);
            }
        return result;
    }

    public static IEnumerable<int[]> Cycles(int[] nodes, List<Link> links, int limit, CancellationToken token = default)
    {
        var position = nodes.Select((v, i) => (v, i)).ToDictionary(x => x.v, x => x.i);
        var neighbours = nodes.ToDictionary(v => v, v => links.Where(e => e.From == v && position.ContainsKey(e.To)).Select(e => e.To).ToArray());
        IEnumerable<int[]> Walk(int start, List<int> path)
        {
            token.ThrowIfCancellationRequested();
            foreach (int next in neighbours[path[^1]])
            {
                if (next == start && path.Count >= 2) yield return path.ToArray();
                else if (path.Count < limit && position[next] > position[start] && !path.Contains(next))
                {
                    path.Add(next); foreach (var c in Walk(start, path)) yield return c; path.RemoveAt(path.Count - 1);
                }
            }
        }
        foreach (int start in nodes) foreach (var c in Walk(start, [start])) yield return c;
    }

    static void BuildOrders(StudyResult r, CancellationToken token)
    {
        int n = r.Modules.Length;
        int[] numbered = Enumerable.Range(0, n).ToArray();
        int[] appearance = r.ModuleRoutes.SelectMany(x => x).Concat(numbered).Distinct().ToArray();
        var links = (from a in numbered from b in numbered where r.Adjacency[a][b] == 1 select new Link(a, b)).ToList();
        r.ModuleComponents = Components(numbered, links, token);
        bool Allowed(int[] order){var pos=new int[n];for(int i=0;i<n;i++)pos[order[i]]=i;return r.ModuleComponents.All(c=>c.Max(m=>pos[m])-c.Min(m=>pos[m])==c.Length-1);}
        var components = Components(appearance, links, token); var byLinks = new List<int>();
        while (components.Count > 0)
        {
            int[] next = components.First(c => components.All(other => c == other || !links.Any(e => other.Contains(e.From) && c.Contains(e.To))));
            byLinks.AddRange(next); components.Remove(next);
        }
        foreach (var (name, order) in new[] { ("Початковий порядок", numbered), ("За першою появою", appearance), ("За зв’язками компонентів", byLinks.ToArray()) })
        {
            if (r.Variants.Any(v => v.Order.SequenceEqual(order))) continue;
            int[] pos = new int[n]; for (int i = 0; i < n; i++) pos[order[i]] = i;
            long length = 0, backMoves = 0; int backLinks = 0;
            foreach (var e in links)
            {
                length += (long)r.Frequencies[e.From][e.To] * Math.Abs(pos[e.From] - pos[e.To]);
                if (pos[e.From] > pos[e.To]) { backLinks++; backMoves += r.Frequencies[e.From][e.To]; }
            }
            r.Variants.Add(new(name, order, length, backLinks, backMoves));
        }
        OrderVariant Evaluate(int[] order, string name)
        {
            int[] pos = new int[n]; for(int i=0;i<n;i++)pos[order[i]]=i;
            long length=0,moves=0;int back=0;
            foreach(var e in links){int w=r.Frequencies[e.From][e.To];length+=(long)w*Math.Abs(pos[e.From]-pos[e.To]);if(pos[e.From]>pos[e.To]){back++;moves+=w;}}
            return new(name,(int[])order.Clone(),length,back,moves);
        }
        var global=r.Variants.OrderBy(v=>v.Length).ThenBy(v=>v.BackMoves).First();
        var selected=r.Variants.Where(v=>Allowed(v.Order)).OrderBy(v=>v.BackMoves).ThenBy(v=>v.BackLinks).ThenBy(v=>v.Length).First();
        bool Better(OrderVariant a,OrderVariant b)=> (a.BackMoves,a.BackLinks,a.Length).CompareTo((b.BackMoves,b.BackLinks,b.Length))<0;
        if(n<=9)
        {
            var order=new int[n];var used=new bool[n];
            void Search(int depth)
            {
                token.ThrowIfCancellationRequested();
                if(depth==n){var v=Evaluate(order,"");r.ExaminedOrders++;if((v.Length,v.BackMoves,v.BackLinks).CompareTo((global.Length,global.BackMoves,global.BackLinks))<0)global=v;if(Allowed(order)){r.AdmissibleOrders++;if(Better(v,selected))selected=v;}return;}
                for(int m=0;m<n;m++)if(!used[m]){used[m]=true;order[depth]=m;Search(depth+1);used[m]=false;}
            }
            Search(0);
            r.Variants.Add(global with{Name="Повний перебір: мінімум L"});
            r.Variants.Add(selected with{Name="Конденсація і повний перебір: обране розміщення"});
        }
        else
        {
            // For larger inputs avoid factorial growth; improve each seed by pair swaps.
            foreach(var seed in r.Variants.Where(v=>Allowed(v.Order)).ToArray())
            {
                var current=seed;bool changed;
                do{changed=false;for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){token.ThrowIfCancellationRequested();var order=(int[])current.Order.Clone();(order[i],order[j])=(order[j],order[i]);var v=Evaluate(order,"");if(Allowed(order)&&Better(v,current)){current=v;changed=true;}}}while(changed);
                if(Better(current,selected))selected=current;
            }
            r.Variants.Add(selected with{Name="Попарні перестановки: евристичний результат"});
        }
        r.BestIndex=Enumerable.Range(0,r.Variants.Count).Where(i=>Allowed(r.Variants[i].Order)).OrderBy(i=>r.Variants[i].BackMoves).ThenBy(i=>r.Variants[i].BackLinks).ThenBy(i=>r.Variants[i].Length).First();
    }

    public static int[][] Matrix(int rows, int cols) => Enumerable.Range(0, rows).Select(_ => new int[cols]).ToArray();
    public static string Ids(IEnumerable<int> ids) => "{" + string.Join(", ", ids.Order().Select(i => i + 1)) + "}";
    static int[] Collapse(IEnumerable<int> values)
    {
        var result = new List<int>(); foreach (int v in values) if (result.Count == 0 || result[^1] != v) result.Add(v);
        return result.ToArray();
    }
}
