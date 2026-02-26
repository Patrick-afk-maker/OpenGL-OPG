using System;
using OpenTK.Graphics.OpenGL4;

namespace OpenGL.Render
{
    public static class ShaderProgram
    {


        public static int Build(string vertexSrc, string fragmentSrc)
        {
            int vs = CompileShader(vertexSrc, ShaderType.VertexShader);
            int fs = CompileShader(fragmentSrc, ShaderType.FragmentShader);

            int program = GL.CreateProgram();
            GL.AttachShader(program, vs);
            GL.AttachShader(program, fs);
            GL.LinkProgram(program);

            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int status);
            if (status == 0)
                throw new Exception($"Program link error:\n{GL.GetProgramInfoLog(program)}");

            GL.DeleteShader(vs);
            GL.DeleteShader(fs);

            return program;
        }

        public static int Build(string vertexSrc, string geometrySrc, string fragmentSrc)
        {
            int vs = CompileShader(vertexSrc, ShaderType.VertexShader);
            int gs = CompileShader(geometrySrc, ShaderType.GeometryShader);
            int fs = CompileShader(fragmentSrc, ShaderType.FragmentShader);

            int program = GL.CreateProgram();
            GL.AttachShader(program, vs);
            GL.AttachShader(program, gs);
            GL.AttachShader(program, fs);
            GL.LinkProgram(program);

            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int status);
            if (status == 0)
                throw new Exception($"Program link error:\n{GL.GetProgramInfoLog(program)}");

            GL.DeleteShader(vs);
            GL.DeleteShader(gs);
            GL.DeleteShader(fs);

            return program;
        }



        private static int CompileShader(string source, ShaderType type)
        {
            int shader = GL.CreateShader(type);
            GL.ShaderSource(shader, source);
            GL.CompileShader(shader);

            GL.GetShader(shader, ShaderParameter.CompileStatus, out int status); //samme proces her, som i Build-metoden
            if (status == 0)
                throw new Exception($"{type} compile error:\n{GL.GetShaderInfoLog(shader)}");


            return shader;
        }
    }
}
