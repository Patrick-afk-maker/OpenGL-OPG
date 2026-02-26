using System.Collections.Generic;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace OpenGL.Render
{
    public class SceneObject
    {
        private int _vao;
        private int _vaoOutline;
        private int _vbo;
        private int _ebo;
        private int _indexCount;


        private readonly PrimitiveType _primitiveType = PrimitiveType.Triangles;
        public int ObjectID { get; private set; }

        public Vector3 Scale = Vector3.One;


        //texture info
        public int DiffuseTex = -1;
        public int NormalTex = -1;
        public int HeightTex = -1;

        public bool UseDiffuse = false;
        public bool UseNormal = false;
        public bool UseHeight = false;

        public bool UseHeightMap = false;

        public List<float> Vertices;
        public List<int> Indices;

        public int VAO => _vao;
        public int VAOOutline => _vaoOutline;

        public bool IsTerrain { get; internal set; }

        public Matrix4 Transform = Matrix4.Identity;


        public SceneObject(List<float> verts, List<int> inds, int id)
        {
            Vertices = verts;
            Indices = inds;
            _primitiveType = PrimitiveType.Triangles;
            ObjectID = id;
            SetupBuffers(verts, inds);
        }

        public SceneObject(List<float> verts, List<int> inds, PrimitiveType type, int id)
        {
            Vertices = verts;
            Indices = inds;
            _primitiveType = type;
            ObjectID = id;
            SetupBuffers(verts, inds);
        }


        private void SetupBuffers(List<float> vertices, List<int> indices)
        {
            _indexCount = indices.Count;

            _vao = GL.GenVertexArray();
            _vbo = GL.GenBuffer();
            _ebo = GL.GenBuffer();

            GL.BindVertexArray(_vao);



            //vbo
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Count * sizeof(float), vertices.ToArray(), BufferUsageHint.DynamicDraw);


            //ebo
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Count * sizeof(int), indices.ToArray(), BufferUsageHint.StaticDraw);

            int stride = 17 * sizeof(float);

            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);

            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));

            GL.EnableVertexAttribArray(2);
            GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));

            GL.EnableVertexAttribArray(3);
            GL.VertexAttribPointer(3, 3, VertexAttribPointerType.Float, false, stride, 8 * sizeof(float));

            GL.EnableVertexAttribArray(4);
            GL.VertexAttribPointer(4, 3, VertexAttribPointerType.Float, false, stride, 11 * sizeof(float));

            GL.EnableVertexAttribArray(5);
            GL.VertexAttribPointer(5, 3, VertexAttribPointerType.Float, false, stride, 14 * sizeof(float));

            GL.BindVertexArray(0);

        }

        public void Draw()
        {
            GL.BindVertexArray(_vao);
            GL.DrawElements(_primitiveType, _indexCount, DrawElementsType.UnsignedInt, 0);
            GL.BindVertexArray(0);
        }

        public void UpdateVBO()
        {
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero,
                Vertices.Count * sizeof(float), Vertices.ToArray());
        }



    }


}
