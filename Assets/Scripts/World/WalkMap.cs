using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Game.World
{
    /// <summary>A point on the walk lines: a segment, and how far along it from its beginning.</summary>
    public readonly struct WalkPoint
    {
        public readonly int Segment;
        public readonly float Along;
        public WalkPoint(int segment, float along) { Segment = segment; Along = along; }
    }

    /// <summary>One straight part of a route. It never leaves its segment.</summary>
    public readonly struct WalkLeg
    {
        public readonly int Segment;
        public readonly float From, To;
        public WalkLeg(int segment, float from, float to) { Segment = segment; From = from; To = to; }
        public float Length => Math.Abs(To - From);
    }

    /// <summary>
    /// Every line of one place, joined into one net. A line joins another where one of its ends touches it.
    /// Lines that only cross are not joined, so stairs can pass in front of a floor. Uses no Unity types.
    /// </summary>
    public sealed class WalkMap
    {
        /// <summary>How close the end of a line must be to another line to join it.</summary>
        public const float JoinDistance = 0.15f;

        /// <summary>A direction this far off a line, or more, does not move along it. It is the cosine of the angle.</summary>
        private const float LeastAgreement = 0.25f;

        private const float Tiny = 0.0005f;

        private readonly struct Segment
        {
            public readonly int A, B;
            public readonly Vector2 From, Direction;
            public readonly float Length;

            public Segment(int a, int b, Vector2 from, Vector2 to)
            {
                A = a;
                B = b;
                From = from;
                Length = Vector2.Distance(from, to);
                Direction = (to - from) / Length;
            }
        }

        private readonly List<Segment> _segments = new List<Segment>();
        private readonly List<Vector2> _nodes = new List<Vector2>();
        private readonly Dictionary<int, List<int>> _segmentsOf = new Dictionary<int, List<int>>();

        public bool IsEmpty => _segments.Count == 0;

        public WalkMap(IEnumerable<IReadOnlyList<Vector2>> lines)
        {
            // Each line starts with nodes of its own.
            var chains = new List<List<int>>();
            foreach (var line in lines.Where(l => l.Count >= 2))
            {
                var chain = new List<int>();
                foreach (var point in line) { chain.Add(_nodes.Count); _nodes.Add(point); }
                chains.Add(chain);
            }

            var same = new Dictionary<int, int>();
            int Root(int node) { while (same.TryGetValue(node, out var next)) node = next; return node; }

            for (var i = 0; i < chains.Count; i++)
                foreach (var end in new[] { chains[i][0], chains[i][chains[i].Count - 1] })
                    for (var j = 0; j < chains.Count; j++)
                    {
                        if (i == j) continue;
                        var touched = Touch(chains[j], _nodes[end]);
                        if (touched >= 0 && Root(touched) != Root(end)) same[Root(end)] = Root(touched);
                    }

            foreach (var chain in chains)
                for (var k = 0; k + 1 < chain.Count; k++)
                {
                    int a = Root(chain[k]), b = Root(chain[k + 1]);
                    if (a == b || Vector2.Distance(_nodes[a], _nodes[b]) < Tiny) continue;
                    Remember(a, _segments.Count);
                    Remember(b, _segments.Count);
                    _segments.Add(new Segment(a, b, _nodes[a], _nodes[b]));
                }
        }

        private void Remember(int node, int segment)
        {
            if (!_segmentsOf.TryGetValue(node, out var list)) _segmentsOf[node] = list = new List<int>();
            list.Add(segment);
        }

        /// <summary>The node of the chain at this point, made on the spot if the point is in the middle of a segment. -1 if it is too far away.</summary>
        private int Touch(List<int> chain, Vector2 point)
        {
            foreach (var node in chain)
                if (Vector2.Distance(_nodes[node], point) <= JoinDistance) return node;
            for (var k = 0; k + 1 < chain.Count; k++)
            {
                Vector2 a = _nodes[chain[k]], b = _nodes[chain[k + 1]];
                var length = Vector2.Distance(a, b);
                if (length < Tiny) continue;
                var along = Vector2.Dot(point - a, (b - a) / length);
                if (along <= 0 || along >= length) continue;
                var on = a + (b - a) / length * along;
                if (Vector2.Distance(on, point) > JoinDistance) continue;
                chain.Insert(k + 1, _nodes.Count);
                _nodes.Add(on);
                return chain[k + 1];
            }
            return -1;
        }

        public Vector2 At(WalkPoint p) => _segments[p.Segment].From + _segments[p.Segment].Direction * p.Along;

        /// <summary>The closest point of the lines. With reachableFrom, only points that can be walked to from there.</summary>
        public WalkPoint Nearest(Vector2 point, WalkPoint? reachableFrom = null)
        {
            if (IsEmpty) throw new InvalidOperationException("There is nothing to walk on");
            var reachable = reachableFrom.HasValue ? Reachable(reachableFrom.Value) : null;
            var best = default(WalkPoint);
            var least = float.MaxValue;
            for (var i = 0; i < _segments.Count; i++)
            {
                var s = _segments[i];
                if (reachable != null && !reachable.Contains(s.A)) continue;
                var along = Math.Max(0, Math.Min(s.Length, Vector2.Dot(point - s.From, s.Direction)));
                var distance = Vector2.DistanceSquared(s.From + s.Direction * along, point);
                if (distance >= least) continue;
                least = distance;
                best = new WalkPoint(i, along);
            }
            return best;
        }

        private HashSet<int> Reachable(WalkPoint from)
        {
            var seen = new HashSet<int> { _segments[from.Segment].A };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                foreach (var i in _segmentsOf[node])
                {
                    var other = _segments[i].A == node ? _segments[i].B : _segments[i].A;
                    if (seen.Add(other)) queue.Enqueue(other);
                }
            }
            return seen;
        }

        /// <summary>The shortest way, or null if the two points are not joined.</summary>
        public IReadOnlyList<WalkLeg> Route(WalkPoint from, WalkPoint to)
        {
            Segment first = _segments[from.Segment], last = _segments[to.Segment];
            if (from.Segment == to.Segment) return new[] { new WalkLeg(from.Segment, from.Along, to.Along) };

            var distance = new Dictionary<int, float> { [first.A] = from.Along };
            var cameBy = new Dictionary<int, int>();   // the segment that led to a node
            if (!distance.ContainsKey(first.B) || distance[first.B] > first.Length - from.Along) distance[first.B] = first.Length - from.Along;

            var open = new HashSet<int>(distance.Keys);
            var done = new HashSet<int>();
            while (open.Count > 0)
            {
                var node = open.OrderBy(n => distance[n]).First();
                open.Remove(node);
                done.Add(node);
                foreach (var i in _segmentsOf[node])
                {
                    var s = _segments[i];
                    var other = s.A == node ? s.B : s.A;
                    var length = distance[node] + s.Length;
                    if (done.Contains(other) || (distance.TryGetValue(other, out var known) && known <= length)) continue;
                    distance[other] = length;
                    cameBy[other] = i;
                    open.Add(other);
                }
            }

            if (!distance.ContainsKey(last.A) && !distance.ContainsKey(last.B)) return null;
            float Total(int node, float rest) => distance.TryGetValue(node, out var d) ? d + rest : float.MaxValue;
            var byA = Total(last.A, to.Along) <= Total(last.B, last.Length - to.Along);

            var legs = new List<WalkLeg> { new WalkLeg(to.Segment, byA ? 0 : last.Length, to.Along) };
            var at = byA ? last.A : last.B;
            while (cameBy.TryGetValue(at, out var i))
            {
                var s = _segments[i];
                var forward = s.B == at;
                legs.Add(new WalkLeg(i, forward ? 0 : s.Length, forward ? s.Length : 0));
                at = forward ? s.A : s.B;
            }
            legs.Add(new WalkLeg(from.Segment, from.Along, at == first.A ? 0 : first.Length));
            legs.Reverse();
            return legs.Where(l => l.Length > Tiny).ToList();
        }

        /// <summary>
        /// Goes along the lines the way the direction points, taking the best line at every join.
        /// Stops at an end, and where no line agrees with the direction. Returns how far it really went.
        /// </summary>
        public WalkPoint Step(WalkPoint from, Vector2 direction, float distance, out float walked)
        {
            walked = 0;
            if (direction.LengthSquared() < Tiny) return from;
            direction = Vector2.Normalize(direction);
            var at = from;
            while (distance > 0)
            {
                var s = _segments[at.Segment];
                var node = at.Along <= Tiny ? s.A : at.Along >= s.Length - Tiny ? s.B : -1;
                var best = LeastAgreement;
                var segment = -1;
                var forward = false;
                foreach (var i in node < 0 ? new List<int> { at.Segment } : _segmentsOf[node])
                {
                    var agreement = Vector2.Dot(_segments[i].Direction, direction);
                    if ((node < 0 || _segments[i].A == node) && agreement > best) { best = agreement; segment = i; forward = true; }
                    if ((node < 0 || _segments[i].B == node) && -agreement > best) { best = -agreement; segment = i; forward = false; }
                }
                if (segment < 0) break;

                var length = _segments[segment].Length;

                // Close to a join one is already on this segment. Starting it again would undo very short steps.
                var along = at.Segment == segment ? at.Along : _segments[segment].A == node ? 0 : length;
                var step = Math.Min(distance, forward ? length - along : along);
                if (step <= 0) break;
                at = new WalkPoint(segment, forward ? along + step : along - step);
                walked += step;
                distance -= step;
            }
            return at;
        }
    }
}
