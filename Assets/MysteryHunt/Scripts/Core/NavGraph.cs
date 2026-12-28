using System.Collections.Generic;

namespace MysteryHunt.Core
{
    [System.Serializable]
    public sealed class RouteTarget
    {
        public string id;
        /// <summary>hide o inspect.</summary>
        public string type;
        public string zone;
        public int node;
        /// <summary>Dónde pararse para usarlo.</summary>
        public float[] pos;
    }

    /// <summary>Caminos de un mapa, calculados por Herramientas/Mapas/rutas.py.</summary>
    [System.Serializable]
    public sealed class RouteDefinition
    {
        public string map;
        /// <summary>x, y, z por punto.</summary>
        public float[] nodes;
        /// <summary>Índice de zona de cada punto.</summary>
        public int[] zones;
        /// <summary>Tres números por tramo: desde, hasta y puerta que atraviesa (-1 si ninguna).</summary>
        public int[] links;
        public string[] doors;
        public RouteTarget[] targets;
    }

    /// <summary>Busca caminos entre puntos del mapa (A*).</summary>
    public sealed class NavGraph
    {
        public RouteDefinition Data;
        public int Count;
        private int[][] near;
        private int[][] nearDoor;
        private float[] cost;
        private int[] from;
        private int[] mark;
        private int stamp = 0;

        public NavGraph(RouteDefinition data)
        {
            this.Data = data;
            this.Count = data.zones.Length;
            this.near = new int[this.Count][];
            this.nearDoor = new int[this.Count][];
            this.cost = new float[this.Count];
            this.from = new int[this.Count];
            this.mark = new int[this.Count];

            int[] degree = new int[this.Count];
            for (int i = 0; i < data.links.Length; i += 3)
            {
                degree[data.links[i]]++;
                degree[data.links[i + 1]]++;
            }
            for (int i = 0; i < this.Count; i++)
            {
                this.near[i] = new int[degree[i]];
                this.nearDoor[i] = new int[degree[i]];
                degree[i] = 0;
            }
            for (int i = 0; i < data.links.Length; i += 3)
            {
                int a = data.links[i];
                int b = data.links[i + 1];
                this.near[a][degree[a]] = b;
                this.nearDoor[a][degree[a]] = data.links[i + 2];
                this.near[b][degree[b]] = a;
                this.nearDoor[b][degree[b]] = data.links[i + 2];
                degree[a]++;
                degree[b]++;
            }
        }

        public float X(int node) { return this.Data.nodes[node * 3]; }
        public float Y(int node) { return this.Data.nodes[node * 3 + 1]; }
        public float Z(int node) { return this.Data.nodes[node * 3 + 2]; }

        public float Distance(int a, int b)
        {
            float dx = this.X(a) - this.X(b);
            float dy = this.Y(a) - this.Y(b);
            float dz = this.Z(a) - this.Z(b);
            return Mathx.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>Punto más cercano. Prefiere la misma zona para no elegir uno al otro lado de la pared.</summary>
        public int Nearest(float x, float y, float z, int zone)
        {
            int best = 0;
            float bestScore = 1e9f;
            for (int i = 0; i < this.Count; i++)
            {
                float dx = this.X(i) - x;
                float dy = (this.Y(i) - y) * 3f;
                float dz = this.Z(i) - z;
                float score = dx * dx + dy * dy + dz * dz;
                if (zone >= 0 && this.Data.zones[i] != zone) score += 9f;
                if (score >= bestScore) continue;
                best = i;
                bestScore = score;
            }
            return best;
        }

        /// <summary>Puerta entre dos puntos vecinos, o -1.</summary>
        public int DoorBetween(int a, int b)
        {
            int[] list = this.near[a];
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == b) return this.nearDoor[a][i];
            }
            return -1;
        }

        /// <summary>Llena path con los puntos desde start hasta goal, ambos incluidos. avoid encarece pasar cerca de ese punto (-1: ninguno).</summary>
        public bool FindPath(int start, int goal, int avoid, List<int> path)
        {
            path.Clear();
            this.stamp += 2;
            int open = this.stamp;
            int closed = this.stamp + 1;
            List<int> queue = new List<int>();
            queue.Add(start);
            this.cost[start] = 0f;
            this.from[start] = -1;
            this.mark[start] = open;

            while (queue.Count > 0)
            {
                int bestAt = 0;
                float bestScore = 1e9f;
                for (int i = 0; i < queue.Count; i++)
                {
                    float score = this.cost[queue[i]] + this.Distance(queue[i], goal);
                    if (score >= bestScore) continue;
                    bestAt = i;
                    bestScore = score;
                }
                int node = queue[bestAt];
                queue[bestAt] = queue[queue.Count - 1];
                queue.RemoveAt(queue.Count - 1);
                if (node == goal)
                {
                    for (int n = goal; n >= 0; n = this.from[n]) path.Add(n);
                    path.Reverse();
                    return true;
                }
                this.mark[node] = closed;

                int[] list = this.near[node];
                for (int i = 0; i < list.Length; i++)
                {
                    int next = list[i];
                    if (this.mark[next] == closed) continue;
                    float value = this.cost[node] + this.Distance(node, next);
                    if (avoid >= 0) value += Mathx.Max(0f, 6f - this.Distance(next, avoid)) * 3f;
                    bool known = this.mark[next] == open;
                    if (known && value >= this.cost[next]) continue;
                    this.cost[next] = value;
                    this.from[next] = node;
                    if (known) continue;
                    this.mark[next] = open;
                    queue.Add(next);
                }
            }
            return false;
        }
    }
}
