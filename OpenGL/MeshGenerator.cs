using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

namespace OpenGL
{
    public class MeshGenerator
    {


        #region wrappers
        public (List<float>, List<int>) CreateTriangle(float width = 1, float height = 1, float depth = 0)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateTriangle(verts, width, height, depth);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public  (List<float>, List<int>) CreateQuad(float width = 1, float height = 1)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateQuad(verts, width, height, 0);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public  (List<float>, List<int>) CreateBox(float width = 1, float height = 1, float depth = 1)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateBox(verts, width, height, depth);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public  (List<float>, List<int>) CreatePlane(float size = 1)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateFlade(verts, size, size, size);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public  (List<float>, List<int>) CreateSubdividedBox(float width = 1, float height = 1, float depth = 1, int divX = 4, int divY = 4, int divZ = 4)
        {
            var verts = new List<float>();
            var inds = new List<int>();
            
            CreateSubdividedBox(verts, width, height, depth, divX, divY, divZ);
            
            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);
            
            return (verts, inds);
        }

        public  (List<float>, List<int>) CreateCylinder(float radius = 1, float height = 1, int segments = 16)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateCylinder(verts, radius, height, segments);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public  (List<float>, List<int>) CreateSphere(float radius = 1, int stacks = 16, int slices = 16)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateSphere(verts, radius, stacks, slices);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public (List<float>, List<int>) CreateLightMarker(float size = 0.2f)
        {
            var verts = new List<float>();
            var inds = new List<int>();
            
            CreateLightMarker(verts, size);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        public (List<float>, List<int>) CreateGrid(int divisions = 10, float size = 10f)
        {
            var verts = new List<float>();
            var inds = new List<int>();

            CreateGrid(verts, divisions, size);

            for (int i = 0; i < verts.Count / 17; i++)
                inds.Add(i);

            return (verts, inds);
        }

        #endregion


        #region implementeringer af geometriske former

        private void CreateTriangle(List<float> verts, float width, float height, float depth)
        {
            float w = width * 0.5f; float h = height * 0.5f; float d = 0f;

            var n = new Vector3(0, 0, 1);

            var a = new Vector3(0, h, d);
            var b = new Vector3(-w, -h, d);
            var c = new Vector3(w, -h, d);

            AddTriangle(
                verts,
                a, b, c,
                new Vector3(1, 0, 0),
                new Vector3(0, 1, 0),
                new Vector3(0, 0, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, 0),
                new Vector2(1, 0),
                n
            );
        }

        private void CreateQuad(List<float> verts, float width, float height, float depth)
        {
            float w = width * 0.5f, h = height * 0.5f, d = 0f;

            var n = new Vector3(0, 0, 1);

            var a = new Vector3(-w, h, d);
            var b = new Vector3(w, h, d);
            var c = new Vector3(w, -h, d);
            var d4 = new Vector3(-w, -h, d);

            AddQuad(
                verts,
                a, b, c, d4,
                new Vector3(1, 0, 0),
                new Vector3(1, 1, 0),
                new Vector3(0, 0, 1),
                new Vector3(0, 1, 0),
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(1, 0),
                new Vector2(0, 0),
                n
            );
        }

        private void CreateBox(List<float> verts, float width, float height, float depth)
        {
            float w = width * 0.5f;
            float h = height * 0.5f;
            float d = depth * 0.5f;

            var col = Vector3.One;

            var uv00 = new Vector2(0, 0);
            var uv10 = new Vector2(1, 0);
            var uv01 = new Vector2(0, 1);
            var uv11 = new Vector2(1, 1);
            //front
            AddQuad(
                verts,
                new Vector3(-w, -h, d),
                new Vector3(-w, h, d),
                new Vector3(w, h, d),
                new Vector3(w, -h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 0, 1));
            //bagside
            AddQuad(
                verts,
                new Vector3(w, -h, -d),
                new Vector3(w, h, -d),
                new Vector3(-w, h, -d),
                new Vector3(-w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 0, -1));
            //top
            AddQuad(
                verts,
                new Vector3(-w, h, d),
                new Vector3(-w, h, -d),
                new Vector3(w, h, -d),
                new Vector3(w, h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 1, 0));
            //bottom
            AddQuad(
                verts,
                new Vector3(-w, -h, -d),
                new Vector3(-w, -h, d),
                new Vector3(w, -h, d),
                new Vector3(w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, -1, 0));
            //left
            AddQuad(
                verts,
                new Vector3(-w, -h, -d),
                new Vector3(-w, h, -d),
                new Vector3(-w, h, d),
                new Vector3(-w, -h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(-1, 0, 0));
            //right
            AddQuad(
                verts,
                new Vector3(w, -h, d),
                new Vector3(w, h, d),
                new Vector3(w, h, -d),
                new Vector3(w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(1, 0, 0));
        }

        private void CreateFlade(List<float> verts, float width, float height, float depth)
        {
            float w = width * 5f;
            float h = height * 0.05f;
            float d = depth * 5f;

            var col = Vector3.One;

            var uv00 = new Vector2(0, 0);
            var uv10 = new Vector2(1, 0);
            var uv01 = new Vector2(0, 1);
            var uv11 = new Vector2(1, 1);

            AddQuad(
                verts,
                new Vector3(-w, -h, d),
                new Vector3(-w, h, d),
                new Vector3(w, h, d),
                new Vector3(w, -h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 0, 1));

            AddQuad(
                verts,
                new Vector3(w, -h, -d),
                new Vector3(w, h, -d),
                new Vector3(-w, h, -d),
                new Vector3(-w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 0, -1));

            AddQuad(
                verts,
                new Vector3(-w, h, d),
                new Vector3(-w, h, -d),
                new Vector3(w, h, -d),
                new Vector3(w, h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, 1, 0));

            AddQuad(
                verts,
                new Vector3(-w, -h, -d),
                new Vector3(-w, -h, d),
                new Vector3(w, -h, d),
                new Vector3(w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(0, -1, 0));

            AddQuad(
                verts,
                new Vector3(-w, -h, -d),
                new Vector3(-w, h, -d),
                new Vector3(-w, h, d),
                new Vector3(-w, -h, d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(-1, 0, 0));

            AddQuad(
                verts,
                new Vector3(w, -h, d),
                new Vector3(w, h, d),
                new Vector3(w, h, -d),
                new Vector3(w, -h, -d),
                col, col, col, col,
                uv00, uv01, uv11, uv10,
                new Vector3(1, 0, 0));
        }

        private void CreateSubdividedBox(List<float> verts, float width, float height, float depth,
                                 int divX, int divY, int divZ)
        {
            float x0 = -width / 2f, y0 = -height / 2f, z0 = -depth / 2f;
            float dx = width / divX;
            float dy = height / divY;
            float dz = depth / divZ;

            Vector3 GetColor(int a, int b, int c)
            {
                bool alt = ((a + b + c) % 2 == 0);
                return alt ? new Vector3(1, 1, 1) : new Vector3(0.2f, 0.6f, 1.0f); //hvid/blå
            }

            // +X
            for (int j = 0; j < divY; j++)
                for (int k = 0; k < divZ; k++)
                {
                    float y = y0 + j * dy;
                    float z = z0 + k * dz;
                    var n = new Vector3(1, 0, 0);
                    var col = GetColor(1, j, k);
                    AddQuad(verts,
                        new Vector3(x0 + width, y, z),
                        new Vector3(x0 + width, y, z + dz),
                        new Vector3(x0 + width, y + dy, z + dz),
                        new Vector3(x0 + width, y + dy, z),
                        col, col, col, col,
                        new Vector2(k / (float)divZ, j / (float)divY),
                        new Vector2(k / (float)divZ, (j + 1) / (float)divY),
                        new Vector2((k + 1) / (float)divZ, (j + 1) / (float)divY),
                        new Vector2((k + 1) / (float)divZ, j / (float)divY),
                        n);
                }

            // -X
            for (int j = 0; j < divY; j++)
                for (int k = 0; k < divZ; k++)
                {
                    float y = y0 + j * dy;
                    float z = z0 + k * dz;
                    var n = new Vector3(-1, 0, 0);
                    var col = GetColor(0, j, k);

                    AddQuad(verts,
                        new Vector3(x0, y, z),
                        new Vector3(x0, y + dy, z),
                        new Vector3(x0, y + dy, z + dz),
                        new Vector3(x0, y, z + dz),
                        col, col, col, col,
                        new Vector2(k / (float)divZ, j / (float)divY),
                        new Vector2(k / (float)divZ, (j + 1) / (float)divY),
                        new Vector2((k + 1) / (float)divZ, (j + 1) / (float)divY),
                        new Vector2((k + 1) / (float)divZ, j / (float)divY),
                        n);
                }

            // +Y
            for (int i = 0; i < divX; i++)
                for (int k = 0; k < divZ; k++)
                {
                    float x = x0 + i * dx;
                    float z = z0 + k * dz;
                    var n = new Vector3(0, 1, 0);
                    var col = GetColor(i, 1, k);
                    AddQuad(verts,
                        new Vector3(x, y0 + height, z),
                        new Vector3(x + dx, y0 + height, z),
                        new Vector3(x + dx, y0 + height, z + dz),
                        new Vector3(x, y0 + height, z + dz),
                        col, col, col, col,
                        new Vector2(i / (float)divX, k / (float)divZ),
                        new Vector2((i + 1) / (float)divX, k / (float)divZ),
                        new Vector2((i + 1) / (float)divX, (k + 1) / (float)divZ),
                        new Vector2(i / (float)divX, (k + 1) / (float)divZ),
                        n);
                }

            // -Y
            for (int i = 0; i < divX; i++)
                for (int k = 0; k < divZ; k++)
                {
                    float x = x0 + i * dx;
                    float z = z0 + k * dz;
                    var n = new Vector3(0, -1, 0);
                    var col = GetColor(i, 0, k);
                    AddQuad(verts,
                        new Vector3(x, y0, z),
                        new Vector3(x, y0, z + dz),
                        new Vector3(x + dx, y0, z + dz),
                        new Vector3(x + dx, y0, z),
                        col, col, col, col,
                        new Vector2(i / (float)divX, k / (float)divZ),
                        new Vector2(i / (float)divX, (k + 1) / (float)divZ),
                        new Vector2((i + 1) / (float)divX, (k + 1) / (float)divZ),
                        new Vector2((i + 1) / (float)divX, k / (float)divZ),
                        n);
                }

            // +Z
            for (int i = 0; i < divX; i++)
                for (int j = 0; j < divY; j++)
                {
                    float x = x0 + i * dx;
                    float y = y0 + j * dy;
                    var n = new Vector3(0, 0, 1);
                    var col = GetColor(i, j, 1);
                    AddQuad(verts,
                        new Vector3(x, y, z0 + depth),
                        new Vector3(x, y + dy, z0 + depth),
                        new Vector3(x + dx, y + dy, z0 + depth),
                        new Vector3(x + dx, y, z0 + depth),
                        col, col, col, col,
                        new Vector2(i / (float)divX, j / (float)divY),
                        new Vector2(i / (float)divX, (j + 1) / (float)divY),
                        new Vector2((i + 1) / (float)divX, (j + 1) / (float)divY),
                        new Vector2((i + 1) / (float)divX, j / (float)divY),
                        n);
                }

            // -Z
            for (int i = 0; i < divX; i++)
                for (int j = 0; j < divY; j++)
                {
                    float x = x0 + i * dx;
                    float y = y0 + j * dy;
                    var n = new Vector3(0, 0, -1);
                    var col = GetColor(i, j, 0);
                    AddQuad(verts,
                        new Vector3(x, y, z0),
                        new Vector3(x + dx, y, z0),
                        new Vector3(x + dx, y + dy, z0),
                        new Vector3(x, y + dy, z0),
                        col, col, col, col,
                        new Vector2(i / (float)divX, j / (float)divY),
                        new Vector2((i + 1) / (float)divX, j / (float)divY),
                        new Vector2((i + 1) / (float)divX, (j + 1) / (float)divY),
                        new Vector2(i / (float)divX, (j + 1) / (float)divY),
                        n);
                }
        }

        private void CreateCylinder(List<float> verts, float radius, float height, int segments)
        {
            float h = height * 0.5f; var col = new Vector3(0f, 0.9f, 0.9f);
            for (int i = 0; i < segments; i++)
            {
                float a1 = (i / (float)segments) * MathF.PI * 2f;
                float a2 = ((i + 1) / (float)segments) * MathF.PI * 2f;
                float x1 = MathF.Cos(a1) * radius, z1 = MathF.Sin(a1) * radius;
                float x2 = MathF.Cos(a2) * radius, z2 = MathF.Sin(a2) * radius;

                var up = new Vector3(0, 1, 0); var down = new Vector3(0, -1, 0);
                var p0 = new Vector3(0, h, 0); var p1 = new Vector3(x2, h, z2); var p2 = new Vector3(x1, h, z1);
                AddTriangle(verts, p0, p1, p2, col, col, col, new Vector2(.5f, .5f), new Vector2((x2 + 1) / 2f, (z2 + 1) / 2f), new Vector2((x1 + 1) / 2f, (z1 + 1) / 2f), up);

                p0 = new Vector3(0, -h, 0); p1 = new Vector3(x1, -h, z1); p2 = new Vector3(x2, -h, z2);
                AddTriangle(verts, p0, p1, p2, col, col, col, new Vector2(.5f, .5f), new Vector2((x1 + 1) / 2f, (z1 + 1) / 2f), new Vector2((x2 + 1) / 2f, (z2 + 1) / 2f), down);

                var n1 = new Vector3(x1, 0, z1).Normalized(); var n2 = new Vector3(x2, 0, z2).Normalized(); var n = (n1 + n2).Normalized();
                var a = new Vector3(x2, -h, z2); var b = new Vector3(x2, h, z2); var c = new Vector3(x1, h, z1); var d = new Vector3(x1, -h, z1);
                AddQuad(verts, a, b, c, d, col, col, col, col, new Vector2((i + 1) / (float)segments, 0), new Vector2((i + 1) / (float)segments, 1), new Vector2(i / (float)segments, 1), new Vector2(i / (float)segments, 0), n);
            }
        }

        private void CreateSphere(List<float> verts, float radius, int stacks, int slices)
        {
            var col = new Vector3(1f, 1f, 0f); //farven

            for (int i = 0; i < stacks; i++)
            {
                float phi1 = MathF.PI * i / stacks;       //syd
                float phi2 = MathF.PI * (i + 1) / stacks; //nord

                for (int j = 0; j < slices; j++)
                {
                    float theta1 = 2 * MathF.PI * j / slices;
                    float theta2 = 2 * MathF.PI * (j + 1) / slices;

                    Vector3 p1 = new Vector3(
                        radius * MathF.Sin(phi1) * MathF.Cos(theta1),
                        radius * MathF.Cos(phi1),
                        radius * MathF.Sin(phi1) * MathF.Sin(theta1));

                    Vector3 p2 = new Vector3(
                        radius * MathF.Sin(phi2) * MathF.Cos(theta1),
                        radius * MathF.Cos(phi2),
                        radius * MathF.Sin(phi2) * MathF.Sin(theta1));

                    Vector3 p3 = new Vector3(
                        radius * MathF.Sin(phi2) * MathF.Cos(theta2),
                        radius * MathF.Cos(phi2),
                        radius * MathF.Sin(phi2) * MathF.Sin(theta2));

                    Vector3 p4 = new Vector3(
                        radius * MathF.Sin(phi1) * MathF.Cos(theta2),
                        radius * MathF.Cos(phi1),
                        radius * MathF.Sin(phi1) * MathF.Sin(theta2));

                    Vector2 uv1 = new Vector2(j / (float)slices, i / (float)stacks);
                    Vector2 uv2 = new Vector2(j / (float)slices, (i + 1) / (float)stacks);
                    Vector2 uv3 = new Vector2((j + 1) / (float)slices, (i + 1) / (float)stacks);
                    Vector2 uv4 = new Vector2((j + 1) / (float)slices, i / (float)stacks);

                    Vector3 n1 = p1.Normalized();
                    Vector3 n2 = p2.Normalized();
                    Vector3 n3 = p3.Normalized();
                    Vector3 n4 = p4.Normalized();

                    AddTriangle(verts, p1, p2, p3, col, col, col, uv1, uv2, uv3, n1);
                    AddTriangle(verts, p1, p3, p4, col, col, col, uv1, uv3, uv4, n1);
                }
            }
        }

        private void CreateLightMarker(List<float> verts, float size)
        {
            float w = size * 0.5f, h = w, d = w;
            var yellow = new Vector3(1f, 1f, 0f);

            void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d4, Vector3 n)
            {
                Vector3 T = Vector3.Normalize(Vector3.Cross(Math.Abs(n.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitX, n));
                Vector3 B = Vector3.Normalize(Vector3.Cross(n, T));

                void Push(Vector3 p, Vector2 uv)
                {
                    verts.AddRange(new float[]
                    {
                        p.X, p.Y, p.Z,
                        yellow.X, yellow.Y, yellow.Z,
                        uv.X, uv.Y,
                        n.X, n.Y, n.Z,
                        B.X, B.Y, B.Z,
                        T.X, T.Y, T.Z
                    });
                }

                Push(a, new Vector2(0, 0)); Push(c, new Vector2(1, 1)); Push(b, new Vector2(1, 0));
                Push(a, new Vector2(0, 0)); Push(d4, new Vector2(0, 1)); Push(c, new Vector2(1, 1));
            }

            AddFace(new Vector3(-w, -h, d), new Vector3(w, -h, d), new Vector3(w, h, d), new Vector3(-w, h, d), new Vector3(0, 0, 1));
            AddFace(new Vector3(w, -h, -d), new Vector3(-w, -h, -d), new Vector3(-w, h, -d), new Vector3(w, h, -d), new Vector3(0, 0, -1));
            AddFace(new Vector3(-w, h, d), new Vector3(w, h, d), new Vector3(w, h, -d), new Vector3(-w, h, -d), new Vector3(0, 1, 0));
            AddFace(new Vector3(-w, -h, -d), new Vector3(w, -h, -d), new Vector3(w, -h, d), new Vector3(-w, -h, d), new Vector3(0, -1, 0));
            AddFace(new Vector3(-w, -h, -d), new Vector3(-w, -h, d), new Vector3(-w, h, d), new Vector3(-w, h, -d), new Vector3(-1, 0, 0));
            AddFace(new Vector3(w, -h, d), new Vector3(w, -h, -d), new Vector3(w, h, -d), new Vector3(w, h, d), new Vector3(1, 0, 0));
        }

        private void CreateGrid(List<float> verts, int divisions, float size)
        {
            float half = size / 2f;
            float step = size / divisions;
            var lineColor = new Vector3(0.3f, 0.3f, 0.3f);  //grå grid-linjer
            var axisColorX = new Vector3(1f, 0f, 0f);       //rød X-akse
            var axisColorZ = new Vector3(0f, 0f, 1f);       //blå Z-akse

            for (int i = 0; i <= divisions; i++)
            {
                float offset = -half + i * step;

                //linjer i X-retning (langs z)
                var col = (Math.Abs(offset) < 0.0001f) ? axisColorZ : lineColor;
                AddLine(verts, new Vector3(-half, 0, offset), new Vector3(half, 0, offset), col);

                //linjer i Z-retning (langs x)
                col = (Math.Abs(offset) < 0.0001f) ? axisColorX : lineColor;
                AddLine(verts, new Vector3(offset, 0, -half), new Vector3(offset, 0, half), col);
            }
        }

        public (List<float> verts, List<int> inds) CreateTerrain(int w, int h, float size)
        {
            List<float> vertices = new();
            List<int> indices = new();

            float half = size * 0.5f;
            float dx = size / (w - 1);
            float dz = size / (h - 1);

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = -half + x * dx;
                    float pz = -half + z * dz;

                    float u = x / (float)(w - 1);
                    float v = 1f - (z / (float)(h - 1));   //vend V så terrain ikke spejlvendes

                    //pos
                    vertices.Add(px);        //X
                    vertices.Add(0f);        //Y 
                    vertices.Add(pz);        //Z

                    //color
                    vertices.Add(1f);
                    vertices.Add(1f);
                    vertices.Add(1f);

                    //UV
                    vertices.Add(u);
                    vertices.Add(v);

                    //normal 
                    vertices.Add(0f);
                    vertices.Add(1f);
                    vertices.Add(0f);

                    //tangent
                    vertices.Add(1f);
                    vertices.Add(0f);
                    vertices.Add(0f);

                    //binormal
                    vertices.Add(0f);
                    vertices.Add(0f);
                    vertices.Add(1f);
                }
            }

            for (int z = 0; z < h - 1; z++)
            {
                for (int x = 0; x < w - 1; x++)
                {
                    int i0 = z * w + x;
                    int i1 = z * w + (x + 1);
                    int i2 = (z + 1) * w + x;
                    int i3 = (z + 1) * w + (x + 1);

                    indices.Add(i0);
                    indices.Add(i2);
                    indices.Add(i1);

                    indices.Add(i1);
                    indices.Add(i2);
                    indices.Add(i3);
                }
            }

            return (vertices, indices);
        }

        public (List<float>, List<int>) CreateSkyboxCube()
        {
            List<float> verts = new();
            List<int> inds = new();

            float[] cubeVerts = {
                -1f,  1f, -1f,
                -1f, -1f, -1f,
                 1f, -1f, -1f,
                 1f, -1f, -1f,
                 1f,  1f, -1f,
                -1f,  1f, -1f,

                -1f, -1f,  1f,
                -1f, -1f, -1f,
                -1f,  1f, -1f,
                -1f,  1f, -1f,
                -1f,  1f,  1f,
                -1f, -1f,  1f,

                 1f, -1f, -1f,
                 1f, -1f,  1f,
                 1f,  1f,  1f,
                 1f,  1f,  1f,
                 1f,  1f, -1f,
                 1f, -1f, -1f,

                -1f, -1f,  1f,
                -1f,  1f,  1f,
                 1f,  1f,  1f,
                 1f,  1f,  1f,
                 1f, -1f,  1f,
                -1f, -1f,  1f,

                -1f,  1f, -1f,
                 1f,  1f, -1f,
                 1f,  1f,  1f,
                 1f,  1f,  1f,
                -1f,  1f,  1f,
                -1f,  1f, -1f,

                -1f, -1f, -1f,
                -1f, -1f,  1f,
                 1f, -1f, -1f,
                 1f, -1f, -1f,
                -1f, -1f,  1f,
                 1f, -1f,  1f
            };

            for (int i = 0; i < cubeVerts.Length; i++)
                verts.Add(cubeVerts[i]);

            for (int i = 0; i < cubeVerts.Length / 3; i++)
                inds.Add(i);

            return (verts, inds);
        }


        #endregion


        #region geometri helpers
        private void AddVertex(List<float> active,
            float x, float y, float z,
            float r, float g, float b,
            float u, float v,
            float nx, float ny, float nz,
            float bx, float by, float bz,
            float tx, float ty, float tz)
        {
            active.AddRange(new[]
            {
                x, y, z,        //pos
                r, g, b,        //color
                u, v,           //uv
                nx, ny, nz,     //normal
                bx, by, bz,     //binormal
                tx, ty, tz      //tangent
            });
        }

        private void AddTriangle(
            List<float> verts,
            Vector3 a, Vector3 b, Vector3 c,
            Vector3 colA, Vector3 colB, Vector3 colC,
            Vector2 uvA, Vector2 uvB, Vector2 uvC,
            Vector3 n)
        {
            CalcTangentBinormal(a, b, c, uvA, uvB, uvC, out var T, out var B);

            var N = n.Normalized();
            T = (T - Vector3.Dot(T, N) * N).Normalized();
            B = Vector3.Cross(N, T).Normalized();

            AddVertex(verts, a.X, a.Y, a.Z, colA.X, colA.Y, colA.Z, uvA.X, uvA.Y, N.X, N.Y, N.Z, B.X, B.Y, B.Z, T.X, T.Y, T.Z);
            AddVertex(verts, b.X, b.Y, b.Z, colB.X, colB.Y, colB.Z, uvB.X, uvB.Y, N.X, N.Y, N.Z, B.X, B.Y, B.Z, T.X, T.Y, T.Z);
            AddVertex(verts, c.X, c.Y, c.Z, colC.X, colC.Y, colC.Z, uvC.X, uvC.Y, N.X, N.Y, N.Z, B.X, B.Y, B.Z, T.X, T.Y, T.Z);
        }

        private void AddQuad(
            List<float> verts,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 colA, Vector3 colB, Vector3 colC, Vector3 colD,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD,
            Vector3 n)
        {
            AddTriangle(verts, a, c, b, colA, colC, colB, uvA, uvC, uvB, n);
            AddTriangle(verts, a, d, c, colA, colD, colC, uvA, uvD, uvC, n);
        }

        private static void CalcTangentBinormal(
            Vector3 p1, Vector3 p2, Vector3 p3,
            Vector2 uv1, Vector2 uv2, Vector2 uv3,
            out Vector3 T, out Vector3 B)
        {
            var edge1 = p2 - p1; var edge2 = p3 - p1;
            var dUV1 = uv2 - uv1; var dUV2 = uv3 - uv1;
            float denom = dUV1.X * dUV2.Y - dUV2.X * dUV1.Y;
            float f = Math.Abs(denom) < 1e-8f ? 0f : 1f / denom;

            T = new Vector3(
                f * (dUV2.Y * edge1.X - dUV1.Y * edge2.X),
                f * (dUV2.Y * edge1.Y - dUV1.Y * edge2.Y),
                f * (dUV2.Y * edge1.Z - dUV1.Y * edge2.Z));
            B = new Vector3(
                f * (-dUV2.X * edge1.X + dUV1.X * edge2.X),
                f * (-dUV2.X * edge1.Y + dUV1.X * edge2.Y),
                f * (-dUV2.X * edge1.Z + dUV1.X * edge2.Z));

            if (f == 0f) { T = Vector3.UnitX; B = Vector3.UnitY; }
        }

        private void AddLine(List<float> verts, Vector3 a, Vector3 b, Vector3 color)
        {
            Vector3 n = Vector3.UnitY; //normal opad
            Vector3 T = Vector3.UnitX;
            Vector3 B = Vector3.UnitZ;
            Vector2 uv = Vector2.Zero;

            verts.AddRange(new float[]
            {
        a.X, a.Y, a.Z,
        color.X, color.Y, color.Z,
        uv.X, uv.Y,
        n.X, n.Y, n.Z,
        B.X, B.Y, B.Z,
        T.X, T.Y, T.Z
            });

            verts.AddRange(new float[]
            {
        b.X, b.Y, b.Z,
        color.X, color.Y, color.Z,
        uv.X, uv.Y,
        n.X, n.Y, n.Z,
        B.X, B.Y, B.Z,
        T.X, T.Y, T.Z
            });
        }


        #endregion 

    }
}
