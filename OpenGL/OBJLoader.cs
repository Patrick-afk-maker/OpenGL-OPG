using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using OpenTK.Mathematics;

namespace OpenGL
{
    public static class OBJLoader
    {
        public static (List<float>, List<int>) Load(string path)
        {
            var vertices = new List<float>(); //den samlede vertex liste
            var indices = new List<int>();

            var positions = new List<Vector3>();
            var texcoords = new List<Vector2>();
            var normals = new List<Vector3>();

            foreach (var raw in File.ReadLines(path)) //læser filen linje for linje 
            {
                //ignorer tomme linjer og kommentarer
                var line = raw.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;
                //raw = rå linje 
                //line = uden whitespace i start og slut 
                //parts = er de rene tegn/tal = string, som vi skal have parset til float

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                switch (parts[0])
                {
                    case "v": //position
                        positions.Add(new Vector3(
                            ParseF(parts[1]),
                            ParseF(parts[2]),
                            ParseF(parts[3])));
                        break;

                    case "vt": //texture
                        texcoords.Add(new Vector2(
                            ParseF(parts[1]),
                            ParseF(parts[2])));
                        break;

                    case "vn": //normal
                        normals.Add(new Vector3(
                            ParseF(parts[1]),
                            ParseF(parts[2]),
                            ParseF(parts[3])));
                        break;

                    case "f": //face


                        var face = new List<(int vi, int ti, int ni)>();
                        for (int i = 1; i < parts.Length; i++)
                        {
                            var idx = parts[i].Split('/');
                            int vi = int.Parse(idx[0]) - 1;
                            int ti = (idx.Length > 1 && idx[1] != "") ? int.Parse(idx[1]) - 1 : -1;
                            int ni = (idx.Length > 2 && idx[2] != "") ? int.Parse(idx[2]) - 1 : -1;
                            face.Add((vi, ti, ni));
                        }

                        //trianguler face (i tilfælde af quad eller n-gon)
                        for (int i = 1; i + 1 < face.Count; i++)
                        {
                            var a = face[0];
                            var b = face[i];
                            var c = face[i + 1];
                            EmitObjTri(vertices, indices, positions, texcoords, normals, a, b, c);
                        }
                        break;
                }
            }

            return (vertices, indices);
        }

        private static float ParseF(string s) =>
            float.Parse(s, CultureInfo.InvariantCulture);

        private static void EmitObjTri(
            List<float> outV,
            List<int> outI,
            List<Vector3> pos,
            List<Vector2> uv,
            List<Vector3> nor,
            (int vi, int ti, int ni) A,
            (int vi, int ti, int ni) B,
            (int vi, int ti, int ni) C)
        {
            var pA = pos[A.vi]; var pB = pos[B.vi]; var pC = pos[C.vi];
            var tA = (A.ti >= 0 && A.ti < uv.Count) ? uv[A.ti] : Vector2.Zero;
            var tB = (B.ti >= 0 && B.ti < uv.Count) ? uv[B.ti] : Vector2.Zero;
            var tC = (C.ti >= 0 && C.ti < uv.Count) ? uv[C.ti] : Vector2.Zero;
            var n = (A.ni >= 0 && A.ni < nor.Count) ? nor[A.ni]
                        : Vector3.Cross(pB - pA, pC - pA).Normalized();

            CalcTangentBinormal(pA, pB, pC, tA, tB, tC, out var T, out var Bn);
            var N = n.Normalized();
            T = (T - Vector3.Dot(T, N) * N).Normalized();
            Bn = Vector3.Cross(N, T).Normalized();

            int baseIndex = outV.Count / 17;

            void Push(Vector3 p, Vector2 uv0)
            {
                outV.AddRange(new float[] {
                    p.X, p.Y, p.Z,
                    1f, 1f, 1f,
                    uv0.X, uv0.Y,
                    N.X, N.Y, N.Z,
                    Bn.X, Bn.Y, Bn.Z,
                    T.X, T.Y, T.Z
                });
            }

            Push(pA, tA);
            Push(pB, tB);
            Push(pC, tC);

            outI.AddRange(new[] { baseIndex, baseIndex + 1, baseIndex + 2 });
        }


        private static void CalcTangentBinormal(
            Vector3 p1, Vector3 p2, Vector3 p3,
            Vector2 uv1, Vector2 uv2, Vector2 uv3,
            out Vector3 T, out Vector3 B)
        {
            var edge1 = p2 - p1;
            var edge2 = p3 - p1;
            var dUV1 = uv2 - uv1;
            var dUV2 = uv3 - uv1;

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
    }
}