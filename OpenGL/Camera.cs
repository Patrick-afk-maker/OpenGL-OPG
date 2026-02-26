using OpenTK.Mathematics;

namespace OpenGL
{
    public class Camera
    {
        public Vector3 Position { get; set; } = new(0, 0, 3);
        public Vector3 Front { get; private set; } = -Vector3.UnitZ;
        public Vector3 Up { get; private set; } = Vector3.UnitY;
        public Vector3 Right => Vector3.Normalize(Vector3.Cross(Front, Up));

        public float Fov { get; set; } = MathHelper.DegreesToRadians(60f);
        public float AspectRatio { get; set; } = 1.0f;
        public float Near { get; set; } = 0.1f;
        public float Far { get; set; } = 100f;


        private float yaw = -MathHelper.PiOver2;
        private float pitch = 0f;


        public Matrix4 GetViewMatrix()
        {
            return Matrix4.LookAt(Position, Position + Front, Up);
        }

        public Matrix4 GetProjectionMatrix()
        {
            return Matrix4.CreatePerspectiveFieldOfView(Fov, AspectRatio, Near, Far);
        }

        public void Move(Vector3 delta)
        {
            Position += delta;
        }

        public void Rotate(float deltaYaw, float deltaPitch)
        {
            yaw += deltaYaw;
            pitch += deltaPitch;


            pitch = MathHelper.Clamp(pitch, -MathHelper.PiOver2 + 0.01f, MathHelper.PiOver2 - 0.01f);

            Front = new Vector3(
                MathF.Cos(pitch) * MathF.Cos(yaw),
                MathF.Sin(pitch),
                MathF.Cos(pitch) * MathF.Sin(yaw)
            ).Normalized();
        }
    }
}
