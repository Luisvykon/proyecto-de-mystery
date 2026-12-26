using System.Collections.Generic;

namespace MysteryHunt.Core
{
    /// <summary>
    /// Genera las mallas 3D originales del juego: cajas redondeadas y cilindros con conicidad.
    /// Varias piezas se acumulan en una sola malla para reducir las llamadas de dibujo.
    /// </summary>
    public sealed class MeshBuilder
    {
        public List<float> Positions = new List<float>();
        public List<float> Normals = new List<float>();
        public List<float> Uvs = new List<float>();
        public List<int> Triangles = new List<int>();
        public int VertexCount = 0;

        // Giro de la pieza que se está agregando, en grados y en el orden de Unity (Z, X, Y).
        private float[] rot = new float[9];

        public void SetRotation(float xDeg, float yDeg, float zDeg)
        {
            float sx = Mathx.Sin(xDeg * Mathx.DegToRad);
            float cx = Mathx.Cos(xDeg * Mathx.DegToRad);
            float sy = Mathx.Sin(yDeg * Mathx.DegToRad);
            float cy = Mathx.Cos(yDeg * Mathx.DegToRad);
            float sz = Mathx.Sin(zDeg * Mathx.DegToRad);
            float cz = Mathx.Cos(zDeg * Mathx.DegToRad);
            this.rot[0] = cy * cz + sy * sx * sz;
            this.rot[1] = -cy * sz + sy * sx * cz;
            this.rot[2] = sy * cx;
            this.rot[3] = cx * sz;
            this.rot[4] = cx * cz;
            this.rot[5] = -sx;
            this.rot[6] = -sy * cz + cy * sx * sz;
            this.rot[7] = sy * sz + cy * sx * cz;
            this.rot[8] = cy * cx;
        }

        private int AddVertex(float cx, float cy, float cz, float x, float y, float z, float nx, float ny, float nz, float u, float v)
        {
            float[] r = this.rot;
            this.Positions.Add(cx + r[0] * x + r[1] * y + r[2] * z);
            this.Positions.Add(cy + r[3] * x + r[4] * y + r[5] * z);
            this.Positions.Add(cz + r[6] * x + r[7] * y + r[8] * z);
            this.Normals.Add(r[0] * nx + r[1] * ny + r[2] * nz);
            this.Normals.Add(r[3] * nx + r[4] * ny + r[5] * nz);
            this.Normals.Add(r[6] * nx + r[7] * ny + r[8] * nz);
            this.Uvs.Add(u);
            this.Uvs.Add(v);
            int index = this.VertexCount;
            this.VertexCount = index + 1;
            return index;
        }

        /// <summary>Detalle de esquina según el tamaño: las piezas pequeñas no gastan triángulos.</summary>
        public static int StepsFor(float radius)
        {
            if (radius < 0.02f) return 0;
            return radius < 0.075f ? 1 : 2;
        }

        /// <summary>Caja con aristas redondeadas. Con radio 0 es una caja normal; con radio = mitad es una esfera.</summary>
        public void AddBox(float cx, float cy, float cz, float w, float h, float d, float radius, int cornerSteps)
        {
            float hx = w * 0.5f;
            float hy = h * 0.5f;
            float hz = d * 0.5f;
            float r = cornerSteps <= 0 ? 0f : Mathx.Clamp(radius, 0f, Mathx.Min(hx, Mathx.Min(hy, hz)));
            int steps = r > 0f ? cornerSteps : 0;
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 0, 1f);
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 0, -1f);
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 1, 1f);
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 1, -1f);
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 2, 1f);
            this.AddFace(cx, cy, cz, hx, hy, hz, r, steps, 2, -1f);
        }

        // axis: 0 = X, 1 = Y, 2 = Z. Cada cara cubre también la parte de esquina que le toca.
        private void AddFace(float cx, float cy, float cz, float hx, float hy, float hz, float r, int steps, int axis, float sign)
        {
            float ha = axis == 0 ? hz : hx;
            float hb = axis == 1 ? hz : hy;
            float hn = axis == 0 ? hx : (axis == 1 ? hy : hz);
            int n = 2 * (steps + 1);
            int[] grid = new int[n * n];

            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    float ta = MeshBuilder.CornerSlope(i, steps);
                    float tb = MeshBuilder.CornerSlope(j, steps);
                    float ia = (i <= steps ? -1f : 1f) * (ha - r);
                    float ib = (j <= steps ? -1f : 1f) * (hb - r);
                    float inv = 1f / Mathx.Sqrt(ta * ta + tb * tb + 1f);
                    float na = ta * inv;
                    float nb = tb * inv;
                    float nn = sign * inv;
                    float a = ia + na * r;
                    float b = ib + nb * r;
                    float c = sign * (hn - r) + nn * r;

                    int index;
                    if (axis == 0) index = this.AddVertex(cx, cy, cz, c, b, a, nn, nb, na, a + cz, b + cy);
                    else if (axis == 1) index = this.AddVertex(cx, cy, cz, a, c, b, na, nn, nb, a + cx, b + cz);
                    else index = this.AddVertex(cx, cy, cz, a, b, c, na, nb, nn, a + cx, b + cy);
                    grid[j * n + i] = index;
                }
            }

            // El sentido del triángulo depende del eje y del lado para que la cara mire hacia afuera.
            bool flip = axis == 2 ? sign > 0f : sign < 0f;
            for (int j = 0; j < n - 1; j++)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    int p00 = grid[j * n + i];
                    int p10 = grid[j * n + i + 1];
                    int p01 = grid[(j + 1) * n + i];
                    int p11 = grid[(j + 1) * n + i + 1];
                    this.AddQuad(p00, p10, p11, p01, flip);
                }
            }
        }

        // Tangente del ángulo de esquina: de 45° a 0 en la primera mitad y de 0 a 45° en la segunda.
        private static float CornerSlope(int i, int steps)
        {
            if (steps == 0) return 0f;
            float quarter = Mathx.Pi * 0.25f;
            if (i <= steps) return -Mathx.Tan(quarter * (steps - i) / steps);
            return Mathx.Tan(quarter * (i - steps - 1) / steps);
        }

        private void AddQuad(int a, int b, int c, int d, bool flip)
        {
            this.Triangles.Add(a);
            this.Triangles.Add(flip ? b : c);
            this.Triangles.Add(flip ? c : b);
            this.Triangles.Add(a);
            this.Triangles.Add(flip ? c : d);
            this.Triangles.Add(flip ? d : c);
        }

        /// <summary>Cilindro vertical con radios distintos abajo y arriba.</summary>
        public void AddCylinder(float cx, float cy, float cz, float bottomRadius, float topRadius, float height, int sides)
        {
            float half = height * 0.5f;
            float slope = (bottomRadius - topRadius) / Mathx.Max(0.0001f, height);
            float inv = 1f / Mathx.Sqrt(1f + slope * slope);
            int first = this.VertexCount;
            for (int i = 0; i <= sides; i++)
            {
                float ang = 2f * Mathx.Pi * i / sides;
                float s = Mathx.Sin(ang);
                float c = Mathx.Cos(ang);
                float u = ang * bottomRadius;
                this.AddVertex(cx, cy, cz, s * bottomRadius, -half, c * bottomRadius, s * inv, slope * inv, c * inv, u, cy - half);
                this.AddVertex(cx, cy, cz, s * topRadius, half, c * topRadius, s * inv, slope * inv, c * inv, u, cy + half);
            }
            for (int i = 0; i < sides; i++)
            {
                int k = first + i * 2;
                this.AddQuad(k, k + 2, k + 3, k + 1, true);
            }
            this.AddDisc(cx, cy, cz, half, topRadius, sides, 1f);
            this.AddDisc(cx, cy, cz, -half, bottomRadius, sides, -1f);
        }

        private void AddDisc(float cx, float cy, float cz, float y, float radius, int sides, float up)
        {
            if (radius <= 0f) return;
            int center = this.AddVertex(cx, cy, cz, 0f, y, 0f, 0f, up, 0f, cx, cz);
            for (int i = 0; i <= sides; i++)
            {
                float ang = 2f * Mathx.Pi * i / sides;
                float x = Mathx.Sin(ang) * radius;
                float z = Mathx.Cos(ang) * radius;
                this.AddVertex(cx, cy, cz, x, y, z, 0f, up, 0f, cx + x, cz + z);
            }
            for (int i = 0; i < sides; i++)
            {
                int k = center + 1 + i;
                this.Triangles.Add(center);
                this.Triangles.Add(up > 0f ? k : k + 1);
                this.Triangles.Add(up > 0f ? k + 1 : k);
            }
        }
    }
}
