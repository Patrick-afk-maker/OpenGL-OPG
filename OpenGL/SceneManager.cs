using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OpenGL.Render;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;


namespace OpenGL.Render
{

    //SceneManager holder styr på alle objekter og står for rendering,
    //teksturer, lighting, picking, heightmaps og mesh-utilities.
    public class SceneManager
    {


        #region alm. shader sources
        private const string VertexSrc =
        @"#version 330 core

        layout (location = 0) in vec3 Pos;
        layout (location = 1) in vec3 Color;
        layout (location = 2) in vec2 UV;
        layout (location = 3) in vec3 Normal;
        layout (location = 4) in vec3 Binormal;
        layout (location = 5) in vec3 Tangent;


        uniform mat4 Projection;
        uniform mat4 View;
        uniform mat4 Model;

        uniform bool  UseModifiers;
        uniform float TwistAmt;
        uniform float BulgeAmt;
        uniform float BulgeRadius;
        uniform vec2  ShearXZ;
        uniform vec3  DeformCenter;
        uniform sampler2D heightMap;
        uniform float heightScale;
        uniform bool UseHeightMap;
        uniform int ObjectID;

        flat out int vObjectID;
        out vec3 vertexColor;
        out vec3 vNormal;
        out vec3 vWorldPos;
        out vec2 texCoord;
        out mat3 TBN;

        out vec3 gsWorldPos;
        out vec3 gsNormal;
        out vec2 gsUVIn;

                                  //deformation functions
        vec3 deformPos(vec3 p)
        {
            if (!UseModifiers)
                return p;

            vec3 q = p - DeformCenter;

            //sdhear in X/Z based on Y
            q.x += ShearXZ.x * q.y;
            q.z += ShearXZ.y * q.y;

            //twist around Y-axis
            float ang = TwistAmt * q.y;
            float c = cos(ang);
            float s = sin(ang);
            vec2 xz = vec2(c * q.x - s * q.z, s * q.x + c * q.z);
            q.x = xz.x;
            q.z = xz.y;

            //bulge (radial scaling)
            float r = length(q);
            if (BulgeRadius > 0.0)
            {
                float t = clamp(1.0 - r / BulgeRadius, 0.0, 1.0);
                float sBulge = 1.0 + BulgeAmt * t;
                q *= sBulge;
            }

            return q + DeformCenter;
        }


        vec3 deformNormal(vec3 p, vec3 originalNormal)                                           
        {
            const float e = 0.001;

            vec3 p0 = deformPos(p);
            vec3 px = deformPos(p + vec3(e, 0, 0)) - p0;
            vec3 py = deformPos(p + vec3(0, e, 0)) - p0;
            vec3 pz = deformPos(p + vec3(0, 0, e)) - p0;


            vec3 n = normalize(cross(px, py) + cross(py, pz) + cross(pz, px));

            if (dot(n, originalNormal) < 0.0)
                n = -n;

            return n;
        }


        void main()
        {
            vObjectID = ObjectID;
            vec3 pDef = Pos;

            if (UseHeightMap)
            {
                float h = texture(heightMap, UV).r;
                pDef.y += h * heightScale;
            }

            //apply deformations
            pDef = deformPos(pDef);
            vec3 nDef = deformNormal(pDef, Normal);

            //transform position to world space
            vec4 worldPos = Model * vec4(pDef, 1.0);
            vWorldPos = worldPos.xyz;

            //prepare normal matrix
            mat3 normalMatrix = transpose(inverse(mat3(Model)));

            //compute final normal (use deformed if enabled)
            vec3 N = normalize(normalMatrix * (UseModifiers ? nDef : Normal));
            vec3 T = normalize(mat3(Model) * Tangent);
            vec3 B = normalize(mat3(Model) * Binormal);

            //re-orthonormalize tangent basis
            T = normalize(T - dot(T, N) * N);
            B = normalize(cross(N, T));
            TBN = mat3(T, B, N);

            //final vertex position
            gl_Position = Projection * View * worldPos;

            //pass varyings til fragment shader
            vertexColor = Color;
            texCoord    = UV;
            vNormal     = N;

            //pass data til geometry shader (grass)
            gsWorldPos = vWorldPos;
            gsNormal   = vNormal;
            gsUVIn     = texCoord;

            //final vertex position
            gl_Position = Projection * View * worldPos;
        }
        ";

        private const string FragmentSrc =
        @"#version 330 core

        uniform bool UseTexture;
        uniform bool UseNormalMap;
        uniform bool UseSpecular;
        uniform bool UseCelShading;
        uniform bool UseCartoonCelShading;

        uniform float LightMarkerFactor;

        uniform vec3 LightPos;
        uniform vec3 ViewPos;
        uniform float shininess;
        uniform vec3 SpecularColor;
        uniform vec3 LightColor;

        uniform sampler2D texture1;
        uniform sampler2D normalMap;

        uniform bool UseObjectAlpha;
        uniform float ObjectAlpha;

        uniform bool PickingMode;

        flat in int vObjectID;
        in vec3 vertexColor;
        in vec3 vWorldPos;
        in vec3 vNormal;
        in vec2 texCoord;
        in mat3 TBN;

        out vec4 FragColor;

        void main()
        {
            // picking mode
            if (PickingMode)
            {
                int id = vObjectID;
                vec3 col = vec3(
                    float(id & 255) / 255.0,
                    float((id >> 8) & 255) / 255.0,
                    float((id >> 16) & 255) / 255.0
                );
                FragColor = vec4(col, 1.0);
                return;
            }

            // base color
            vec3 baseColor = vertexColor;
            if (UseTexture)
                baseColor = texture(texture1, texCoord).rgb;

            // normal
            vec3 N = normalize(vNormal);
            if (UseNormalMap)
            {
                vec3 tn = texture(normalMap, texCoord).rgb * 2.0 - 1.0;
                N = normalize(TBN * tn);
            }

            // lighting
            vec3 Ldir = LightPos - vWorldPos;
            float dist = length(Ldir);
            vec3 L = normalize(Ldir);
            vec3 V = normalize(ViewPos - vWorldPos);
            vec3 H = normalize(L + V);

            float k0 = 1.0;
            float k1 = 0.09;
            float k2 = 0.032;
            float attenuation = 1.0 / (k0 + k1 * dist + k2 * dist * dist);

            float NdotL = max(dot(N, L), 0.0);
            vec3 ambient = 0.3 * baseColor;
            vec3 diffuse = NdotL * baseColor;

            // specular
            float specStrength = 0.0;
            if (UseSpecular && NdotL > 0.0)
            {
                float NdotH = max(dot(N, H), 0.0);
                specStrength = pow(NdotH, shininess);
            }
            vec3 specular = SpecularColor * specStrength;

            vec3 color = LightColor * (ambient + diffuse + specular);

            // cel shading
            if (UseCelShading || UseCartoonCelShading)
            {
                float levels = 3.0;
                float quantized = floor(NdotL * levels) / (levels - 1.0);
                diffuse = quantized * baseColor;

                if (UseCartoonCelShading)
                {
                    float angle = dot(N, V);
                    if (angle < 0.3)
                    {
                        FragColor = vec4(0,0,0,1);
                        return;
                    }
                }

                color = LightColor * (0.4 * baseColor + diffuse);
            }

            color *= attenuation;

            // light marker blend
            vec3 emissive = vec3(1,1,0);
            vec3 finalColor = mix(color, emissive, LightMarkerFactor);
            float alphaLM = mix(1.0, 0.8, LightMarkerFactor);

            float a = UseObjectAlpha ? ObjectAlpha : alphaLM;
            FragColor = vec4(finalColor, a);
        }";

        private const string FragmentGrassSrc =
        @"#version 330 core

        uniform vec3 LightPos;
        uniform vec3 LightColor;
        uniform sampler2D grassTex;

        in vec2 gsUV;
        in vec3 gsWorldPosOut;
        in vec3 gsNormalOut;

        out vec4 FragColor;

        void main()
        {
            vec4 c = texture(grassTex, gsUV);
            if (c.a < 0.4)
                discard;

            vec3 N = normalize(gsNormalOut);
            vec3 L = normalize(LightPos - gsWorldPosOut);

            float diff = max(dot(N, L), 0.0);
            diff = pow(diff, 0.7);

            float dist = length(LightPos - gsWorldPosOut);
            float attenuation = 1.0 / (1.0 + 0.09 * dist + 0.032 * dist * dist);

            vec3 litColor = c.rgb * diff * attenuation;

            FragColor = vec4(litColor, c.a);
        }";


        #endregion


        #region Skybox shader sources
        private const string SkyboxVertexSrc =
        @"#version 330 core

        layout (location = 0) in vec3 aPos;

        out vec3 TexCoords;

        uniform mat4 Projection;
        uniform mat4 View;

        void main()
        {
            TexCoords = aPos;

            mat4 viewNoTranslation = mat4(mat3(View));

            gl_Position = Projection * viewNoTranslation * vec4(aPos, 1.0);

            gl_Position = gl_Position.xyww;
        }
        ";

        private const string SkyboxFragmentSrc =
        @"#version 330 core

        out vec4 FragColor;

        in vec3 TexCoords;

        uniform samplerCube skybox;

        void main()
        {
            FragColor = texture(skybox, TexCoords);
        }
        ";



        #endregion


        #region Outline shader sources

        private const string OutlineVertexSrc =
        @"#version 330 core

        layout (location = 0) in vec3 aPos;
        layout (location = 3) in vec3 aNormal;

        uniform mat4 Model;
        uniform mat4 View;
        uniform mat4 Projection;
        uniform float OutlineThickness;

        void main()
        {
            vec3 expandedNormal = aPos + aNormal * OutlineThickness;

            float scale = 1.02; // tweakable
            vec3 expandedScale = aPos * scale;

            vec3 finalPos = mix(expandedScale, expandedNormal, 0.5);

            gl_Position = Projection * View * Model * vec4(finalPos, 1.0);
        }";


        private const string OutlineFragmentSrc =
        @"#version 330 core
        
        uniform vec3 outlineColor;

        out vec4 FragColor;

        void main()
        {
            FragColor = vec4(outlineColor, 0.25);  
        }";

        #endregion


        #region Wireframe (Geometry Shader)

        private const string WireframeVertexSrc =
        @"#version 330 core

        layout (location = 0) in vec3 aPos;

        uniform mat4 Model;
        uniform mat4 View;
        uniform mat4 Projection;

        void main()
        {
            gl_Position = Projection * View * Model * vec4(aPos, 1.0);
        }";

        private const string WireframeGeometrySrc =
        @"#version 330 core

        layout (triangles) in;
        layout (line_strip, max_vertices = 4) out;

        void main()
        {
            // Tegn trekantens kant som line-strip: v0 -> v1 -> v2 -> v0
            gl_Position = gl_in[0].gl_Position;
            EmitVertex();

            gl_Position = gl_in[1].gl_Position;
            EmitVertex();

            gl_Position = gl_in[2].gl_Position;
            EmitVertex();

            gl_Position = gl_in[0].gl_Position;
            EmitVertex();

            EndPrimitive();
        }";

        private const string WireframeFragmentSrc =
        @"#version 330 core

        uniform vec3 WireColor;
        out vec4 FragColor;

        void main()
        {
            FragColor = vec4(WireColor, 1.0);
        }";

        #endregion


        #region Grass (Geometry Shader)

        private const string GrassGeometrySrc =
        @"#version 330 core

        layout (triangles) in;
        layout (triangle_strip, max_vertices = 36) out;

        in vec3 gsWorldPos[];
        in vec3 gsNormal[];
        in vec2 gsUVIn[];

        out vec2 gsUV;
        out vec3 gsWorldPosOut;
        out vec3 gsNormalOut;
        out float gsIsGrass;

        uniform mat4 View;
        uniform mat4 Projection;

        uniform float grassHeight;
        uniform float grassWidth;
        uniform float grassDensity;

        uniform float time;
        uniform float windStrength;
        uniform vec2 windDir;

        float hash(vec2 p)
        {
            return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
        }

        void EmitSingleQuad(vec3 center, vec3 right, vec3 up, vec3 sway)
        {
            vec3 p0 = center + (-right * grassWidth);
            vec3 p1 = center + ( right * grassWidth);
            vec3 p2 = p0 + up * grassHeight + sway;
            vec3 p3 = p1 + up * grassHeight + sway;

            gsIsGrass = 1.0;
            gsWorldPosOut = p0;
            gsNormalOut   = up;
            gsUV          = vec2(0,1);
            gl_Position   = Projection * View * vec4(p0,1);
            EmitVertex();

            gsIsGrass = 1.0;
            gsWorldPosOut = p1;
            gsNormalOut   = up;
            gsUV          = vec2(1,1);
            gl_Position   = Projection * View * vec4(p1,1);
            EmitVertex();

            gsIsGrass = 1.0;
            gsWorldPosOut = p2;
            gsNormalOut   = up;
            gsUV          = vec2(0,0);
            gl_Position   = Projection * View * vec4(p2,1);
            EmitVertex();
            EndPrimitive();

            gsIsGrass = 1.0;
            gsWorldPosOut = p2;
            gsNormalOut   = up;
            gsUV          = vec2(0,0);
            gl_Position   = Projection * View * vec4(p2,1);
            EmitVertex();

            gsIsGrass = 1.0;
            gsWorldPosOut = p1;
            gsNormalOut   = up;
            gsUV          = vec2(1,1);
            gl_Position   = Projection * View * vec4(p1,1);
            EmitVertex();

            gsIsGrass = 1.0;
            gsWorldPosOut = p3;
            gsNormalOut   = up;
            gsUV          = vec2(1,0);
            gl_Position   = Projection * View * vec4(p3,1);
            EmitVertex();
            EndPrimitive();
        }

        void EmitCrossQuads(vec3 center, vec3 up)
        {
            vec3 temp = abs(up.y) > 0.99 ? vec3(1,0,0) : vec3(0,1,0);
            vec3 rightBase   = normalize(cross(up, temp));
            vec3 forwardBase = normalize(cross(rightBase, up));

            float swayAmount = sin(time * 2.0 + center.x * 0.5 + center.z * 0.3) * windStrength;
            vec3 swayDir = normalize(vec3(windDir.x, 0, windDir.y));
            vec3 sway = swayDir * swayAmount;

            for (int i = 0; i < 3; i++)
            {
                float angle = 6.2831853 * (float(i) / 3.0);
                vec3 right = rightBase * cos(angle) + forwardBase * sin(angle);
                EmitSingleQuad(center, right, up, sway);
            }
        }

        void main()
        {
            vec3 center = (gsWorldPos[0] + gsWorldPos[1] + gsWorldPos[2]) / 3.0;
            vec3 up = normalize(gsNormal[0] + gsNormal[1] + gsNormal[2]);
            vec2 uvCenter = (gsUVIn[0] + gsUVIn[1] + gsUVIn[2]) / 3.0;

            float rnd = hash(uvCenter * 200.0);
            if (rnd > grassDensity)
                return;

            EmitCrossQuads(center, up);
        }";

        #endregion


        #region Normal visualization (Geometry Shader)

        private const string NormalVertexSrc =
        @"#version 330 core

        layout (location = 0) in vec3 aPos;
        layout (location = 3) in vec3 aNormal;

        uniform mat4 Model;
        uniform mat4 View;
        uniform mat4 Projection;

        out VS_OUT {
            vec3 WorldPos;
            vec3 Normal;
        } vs_out;

        void main()
        {
            vec4 worldPos = Model * vec4(aPos, 1.0);
            vs_out.WorldPos = worldPos.xyz;

            mat3 normalMatrix = transpose(inverse(mat3(Model)));
            vs_out.Normal = normalize(normalMatrix * aNormal);

            gl_Position = Projection * View * worldPos;
        }";

        private const string NormalGeometrySrc =
        @"#version 330 core

        layout (triangles) in;
        layout (line_strip, max_vertices = 6) out;

        uniform mat4 View;
        uniform mat4 Projection;
        uniform float NormalLength;

        in VS_OUT {
            vec3 WorldPos;
            vec3 Normal;
        } gs_in[];

        void main()
        {
            for (int i = 0; i < 3; ++i)
            {
                vec3 p = gs_in[i].WorldPos;
                vec3 n = normalize(gs_in[i].Normal);

                vec4 startPos = Projection * View * vec4(p, 1.0);
                vec4 endPos   = Projection * View * vec4(p + n * NormalLength, 1.0);

                gl_Position = startPos;
                EmitVertex();

                gl_Position = endPos;
                EmitVertex();

                EndPrimitive();
            }
        }";

        private const string NormalFragmentSrc =
        @"#version 330 core

        uniform vec3 NormalColor;
        out vec4 FragColor;

        void main()
        {
            FragColor = vec4(NormalColor, 1.0);
        }";

        #endregion


        #region fields

        private int _program;
        private readonly List<SceneObject> _objects = new();
        private int _nextID = 1;

        private int _vaoOutline;
        private int _outlineShader;
        public SceneObject SelectedObject;

        // Geometry Shader programmer
        private int _wireframeProgram;
        private int _normalsProgram;
        private int _grassProgram;

        // Debug toggles
        public bool ShowWireframe { get; set; } = false;
        public bool ShowNormals { get; set; } = false;


        //uniform locations
        private int uModel, uView, uProjection;
        private int uLightPos, uViewPos, uLightColor, uObjectColor;
        private int uUseSpecular, uUseCel, uUseCartoon, uUseMods;
        private int uTwist, uBulge, uBulgeRad, uShearXZ, uDeformCenter;
        private int uLightMarkerFactor;
        private int uSpecularColor, uShininess;

        private int uHeightMap, uHeightScale, uUseHeightMap;
        private int uUseTexture, uUseNormalMap;
        private int uTexture1, uNormalMap;

        private int uObjectID, uPickingMode;

        // grass uniforms (geometry program)
        private int gView, gProjection;
        private int gGrassDensity, gGrassHeight, gGrassWidth;
        private int gTime, gWindStrength, gWindDir;
        private int gGrassTex;
        private int gModel;
        private int gUseHeightMap;
        private int gHeightMap;
        private int gHeightScale;
        private int gUseMods;
        private int gTwist;
        private int gBulge;
        private int gBulgeRad;
        private int gShearXZLoc;
        private int gDeformCenterLoc;

        //textures
        public int DiffuseTex
        {
            get => _diffuseTex;
            set => _diffuseTex = value;
        }
        private int _diffuseTex = -1; 
        private int _normalTex = -1;
        private int _heightTex = -1;
        private int _grassTex = -1;

        //helpers
        private SceneObject _lightMarker;
        private SceneObject _grid;
        private readonly MeshGenerator _meshGen = new();

        //Skybox
        private int _skyboxVAO = -1;
        private int _skyboxVBO = -1;
        private int _skyboxProgram = -1;
        private int _skyboxCubemap = -1;

        private int _uSkyboxView;
        private int _uSkyboxProjection;


        #endregion


        #region properties

        // shading
        public bool UseSpecular { get; set; } = true;
        public bool UseCelShading { get; set; } = false;
        public bool UseCartoonCelShading { get; set; } = false;

        // modifiers
        public bool UseModifiers { get; set; } = false;

        // GRASS — her skal dine properties stå
        public bool UseGrassGeometry { get; set; } = false;
        public float GrassDensity { get; set; } = 0.5f;
        public float GrassScale { get; set; } = 1.0f;
        public Vector2 GlobalWindDir { get; set; } = new Vector2(0, 1);
        public float WindStrength { get; set; } = 0.2f;

        // grid
        public bool UseGrid = false;

        //modifier inputs
        public float TwistAmt { get; set; }
        public float BulgeAmt { get; set; }
        public float BulgeRadius { get; set; }
        public Vector2 ShearXZ { get; set; } = Vector2.Zero;
        public Vector3 DeformCenter { get; set; } = Vector3.Zero;



        //lighting
        public Vector3 LightPos { get; set; } = new(0f, 2f, 1f);
        public Vector3 LightColor { get; set; } = new(1f, 1f, 1f);
        public Vector3 SpecularColor { get; set; } = new(1f, 1f, 1f);
        public float Shininess { get; set; } = 32f;

        //textures
        public bool UseTexture { get; set; }
        public bool UseNormalMap { get; set; }

        //heightmap
        public bool UseHeightMap { get; set; }
        public bool UseCPUHeight { get; set; }
        public float HeightScale { get; set; } = 5f;
        public Image<Rgba32> HeightmapCPU { get; set; }
        public int TerrainWidth { get; set; } = 256;
        public int TerrainHeight { get; set; } = 256;

        public string LastHeightmapPath;

        #endregion


        #region initialization

        private string InsertDefineAfterVersion(string src)
        {
            int newline = src.IndexOf('\n');
            return src.Insert(newline + 1, "#define USE_GS\n");
        }
        public void Initialize()                                          //alt initialisering                  (størrelsen af grid og lightmarker)
        {
            // HOVEDPROGRAM – UDEN Geometry Shader
            _program = ShaderProgram.Build(VertexSrc, FragmentSrc);
            GL.UseProgram(_program);

            // GRASS – VS + GS + separat FS til græs
            _grassProgram = ShaderProgram.Build(VertexSrc, GrassGeometrySrc,FragmentGrassSrc);

            // SKYBOX – UDEN Geometry Shader
            _skyboxProgram = ShaderProgram.Build(SkyboxVertexSrc, SkyboxFragmentSrc);

            _uSkyboxView = GL.GetUniformLocation(_skyboxProgram, "View");
            _uSkyboxProjection = GL.GetUniformLocation(_skyboxProgram, "Projection");

            // OUTLINE – UDEN Geometry Shader
            _outlineShader = ShaderProgram.Build(OutlineVertexSrc, OutlineFragmentSrc);

            // Geometry Shader programmer – KUN HER skal GS bruges
            _wireframeProgram = ShaderProgram.Build(
                WireframeVertexSrc,
                WireframeGeometrySrc,
                WireframeFragmentSrc);

            _normalsProgram = ShaderProgram.Build(
                NormalVertexSrc,
                NormalGeometrySrc,
                NormalFragmentSrc);

            GetUniformLocations();
            InitUniformDefaults();
            GetGrassUniformLocations();


            //light marker
            (var lmVerts, var lmInds) = _meshGen.CreateLightMarker(0.10f);
            _lightMarker = new SceneObject(lmVerts, lmInds, PrimitiveType.Triangles, _nextID++);

            //grid
            (var gridVerts, var gridInds) = _meshGen.CreateGrid(30, 30f);                                
            _grid = new SceneObject(gridVerts, gridInds, PrimitiveType.Lines, _nextID++);

            SetupSkyboxBuffers();
        }

        #endregion


        #region render loop

        public void Render(Camera camera)
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // Skybox først
            RenderSkybox(camera);

            if (!ShowWireframe)
            {
                // Kun brug hovedprogrammet, når vi IKKE er i wireframe-mode
                GL.UseProgram(_program);

                UploadCameraUniforms(camera);
                UploadLightingUniforms();
                UploadModifierUniforms();
                UploadTextureUniforms();

                foreach (var obj in _objects)
                {
                    RenderObject(obj, camera);
                }

                RenderLightMarker();

                // Outline giver kun mening på fyldte objekter
                if (SelectedObject != null)
                    RenderOutlineOnly(SelectedObject, camera);
            }

            if (UseGrid)
                RenderGrid();

            // Geometry Shader overlays
            RenderWireframeOverlay(camera);  // tegner hele objektet som wireframe
            RenderNormalsOverlay(camera);    // kan stadig vises oven i
        }




        private void UploadCameraUniforms(Camera camera)
        {
            var view = camera.GetViewMatrix();
            var proj = camera.GetProjectionMatrix();

            GL.UniformMatrix4(uView, false, ref view);
            GL.UniformMatrix4(uProjection, false, ref proj);
            GL.Uniform3(uViewPos, camera.Position);
        }

        private void UploadLightingUniforms()
        {
            GL.Uniform3(uLightPos, LightPos);
            GL.Uniform3(uLightColor, LightColor);
            GL.Uniform3(uSpecularColor, SpecularColor);
            GL.Uniform1(uShininess, Shininess);
        }

        private void UploadModifierUniforms()
        {
            GL.Uniform1(uUseSpecular, UseSpecular ? 1 : 0);
            GL.Uniform1(uUseCel, UseCelShading ? 1 : 0);
            GL.Uniform1(uUseCartoon, UseCartoonCelShading ? 1 : 0);
            GL.Uniform1(uUseMods, UseModifiers ? 1 : 0);

            GL.Uniform1(uTwist, TwistAmt);
            GL.Uniform1(uBulge, BulgeAmt);
            GL.Uniform1(uBulgeRad, BulgeRadius);
            GL.Uniform2(uShearXZ, ShearXZ);
            GL.Uniform3(uDeformCenter, DeformCenter);
        }

        private void UploadTextureUniforms()
        {
            GL.Uniform1(uHeightScale, HeightScale);

            if (_heightTex >= 0)
            {
                GL.ActiveTexture(TextureUnit.Texture2);
                GL.BindTexture(TextureTarget.Texture2D, _heightTex);
                GL.Uniform1(uHeightMap, 2);
            }
        }


        private void RenderOutlineOnly(SceneObject obj, Camera camera)
        {
            if (obj == null) return;

            GL.UseProgram(_outlineShader);

            Matrix4 view = camera.GetViewMatrix();
            Matrix4 proj = camera.GetProjectionMatrix();

            Matrix4 model = Matrix4.CreateScale(obj.Scale) * obj.Transform;

            GL.UniformMatrix4(GL.GetUniformLocation(_outlineShader, "View"), false, ref view);
            GL.UniformMatrix4(GL.GetUniformLocation(_outlineShader, "Projection"), false, ref proj);
            GL.UniformMatrix4(GL.GetUniformLocation(_outlineShader, "Model"), false, ref model);

            GL.Uniform3(GL.GetUniformLocation(_outlineShader, "outlineColor"), new Vector3(1, 1, 0));
            GL.Uniform1(GL.GetUniformLocation(_outlineShader, "OutlineThickness"), 0.03f);

            //GL.Disable(EnableCap.CullFace); //midlertidigt
            GL.DepthMask(false);

            GL.BindVertexArray(obj.VAO);
            GL.DrawElements(PrimitiveType.Triangles, obj.Indices.Count, DrawElementsType.UnsignedInt, 0);

            GL.DepthMask(true);
        }






        //objekter, LightMarker og Grid
        private void RenderObject(SceneObject obj, Camera camera)
        {
            
            //TEXTURES
            UploadObjectTextures(obj);

            //HEIGHTMAP
            GL.Uniform1(uUseHeightMap, (!UseCPUHeight && obj.UseHeightMap) ? 1 : 0);

            //OBJECT UNIFORMS
            GL.Uniform1(uObjectID, obj.ObjectID);

            Matrix4 model =
                Matrix4.CreateScale(obj.Scale) *
                obj.Transform;

            GL.UniformMatrix4(uModel, false, ref model);


            obj.Draw();

            // Andet pass: græs via geometry shader
            if (UseGrassGeometry && obj.IsTerrain && _grassTex > 0)
                if (UseGrassGeometry && obj.IsTerrain && _grassTex > 0)
                {
                    GL.UseProgram(_grassProgram);

                    Matrix4 view = camera.GetViewMatrix();
                    Matrix4 proj = camera.GetProjectionMatrix();

                    GL.UniformMatrix4(gView, false, ref view);
                    GL.UniformMatrix4(gProjection, false, ref proj);

                    //Model-matrix for terrænet (samme som i første pass)
                    Matrix4 grassModel =
                        Matrix4.CreateScale(obj.Scale) *
                        obj.Transform;

                    GL.UniformMatrix4(gModel, false, ref grassModel);

                    //modifiers (twist, bulge, shear osv.) – så grass VS deformer på samme måde
                    GL.Uniform1(gUseMods, UseModifiers ? 1 : 0);
                    GL.Uniform1(gTwist, TwistAmt);
                    GL.Uniform1(gBulge, BulgeAmt);
                    GL.Uniform1(gBulgeRad, BulgeRadius);
                    GL.Uniform2(gShearXZLoc, ShearXZ);
                    GL.Uniform3(gDeformCenterLoc, DeformCenter);

                    //heightmap-info – så gsWorldPos følger terrænets højde
                    int useHM = (!UseCPUHeight && obj.UseHeightMap && obj.HeightTex >= 0) ? 1 : 0;
                    GL.Uniform1(gUseHeightMap, useHM);
                    GL.Uniform1(gHeightScale, HeightScale);

                    if (useHM == 1)
                    {
                        GL.ActiveTexture(TextureUnit.Texture2);
                        GL.BindTexture(TextureTarget.Texture2D, obj.HeightTex);
                        GL.Uniform1(gHeightMap, 2);   // sampler2D heightMap -> texture unit 2
                    }

                    // Lys til grass-fragment-shaderen
                    GL.Uniform3(GL.GetUniformLocation(_grassProgram, "LightPos"), LightPos);
                    GL.Uniform3(GL.GetUniformLocation(_grassProgram, "LightColor"), LightColor);

                    // Grass-parametre
                    GL.Uniform1(gGrassHeight, 0.4f * GrassScale);
                    GL.Uniform1(gGrassWidth, 0.1f * GrassScale);
                    GL.Uniform1(gGrassDensity, GrassDensity);

                    // Tid og vind
                    GL.Uniform1(gTime, (float)Environment.TickCount / 1000f);
                    GL.Uniform1(gWindStrength, WindStrength);
                    GL.Uniform2(gWindDir, GlobalWindDir);

                    // Grass-tekstur (RGBA, fx din grass.tga)
                    GL.ActiveTexture(TextureUnit.Texture3);
                    GL.BindTexture(TextureTarget.Texture2D, _grassTex);
                    GL.Uniform1(gGrassTex, 3);

                    GL.Disable(EnableCap.CullFace);
                    obj.Draw();
                    GL.Enable(EnableCap.CullFace);
                }

        }


        private void RenderLightMarker()
        {
            if (_lightMarker == null) return;

            GL.Uniform1(uUseMods, 0);
            GL.Uniform1(uUseHeightMap, 0);

            var model = Matrix4.CreateTranslation(LightPos);
            GL.UniformMatrix4(uModel, false, ref model);

            GL.Uniform1(uLightMarkerFactor, 1.0f);
            _lightMarker.Draw();
            GL.Uniform1(uLightMarkerFactor, 0.0f);

            GL.Uniform1(uUseMods, UseModifiers ? 1 : 0);
        }

        private void RenderGrid()
        {
            if (_grid == null) return;

            GL.Uniform1(uUseMods, 0);
            GL.Uniform1(uUseHeightMap, 0);

            var model = Matrix4.Identity;
            GL.UniformMatrix4(uModel, false, ref model);

            _grid.Draw();

            GL.Uniform1(uUseMods, UseModifiers ? 1 : 0);
        }

        private void RenderWireframeOverlay(Camera camera)
        {
            if (!ShowWireframe || _wireframeProgram <= 0)
                return;

            GL.UseProgram(_wireframeProgram);

            Matrix4 view = camera.GetViewMatrix();
            Matrix4 proj = camera.GetProjectionMatrix();

            int locView = GL.GetUniformLocation(_wireframeProgram, "View");
            int locProj = GL.GetUniformLocation(_wireframeProgram, "Projection");
            int locModel = GL.GetUniformLocation(_wireframeProgram, "Model");
            int locColor = GL.GetUniformLocation(_wireframeProgram, "WireColor");

            GL.UniformMatrix4(locView, false, ref view);
            GL.UniformMatrix4(locProj, false, ref proj);
            GL.Uniform3(locColor, new Vector3(0f, 0f, 0f)); // sort wireframe

            foreach (var obj in _objects)
            {
                Matrix4 model =
                    Matrix4.CreateScale(obj.Scale) *
                    obj.Transform;

                GL.UniformMatrix4(locModel, false, ref model);
                obj.Draw();
            }
        }

        private void RenderNormalsOverlay(Camera camera)
        {
            if (!ShowNormals || _normalsProgram <= 0)
                return;

            GL.UseProgram(_normalsProgram);

            Matrix4 view = camera.GetViewMatrix();
            Matrix4 proj = camera.GetProjectionMatrix();

            int locView = GL.GetUniformLocation(_normalsProgram, "View");
            int locProj = GL.GetUniformLocation(_normalsProgram, "Projection");
            int locModel = GL.GetUniformLocation(_normalsProgram, "Model");
            int locLength = GL.GetUniformLocation(_normalsProgram, "NormalLength");
            int locColor = GL.GetUniformLocation(_normalsProgram, "NormalColor");

            GL.UniformMatrix4(locView, false, ref view);
            GL.UniformMatrix4(locProj, false, ref proj);
            GL.Uniform1(locLength, 0.1f);                        // længde på normal-linjer
            GL.Uniform3(locColor, new Vector3(1f, 1f, 0f));      // gul farve

            foreach (var obj in _objects)
            {
                Matrix4 model =
                    Matrix4.CreateScale(obj.Scale) *
                    obj.Transform;

                GL.UniformMatrix4(locModel, false, ref model);
                obj.Draw();
            }

            // tilbage til hovedprogram håndteres i Render()
        }



        #endregion


        #region uniforms

        private void GetUniformLocations()
        {
            uModel = GL.GetUniformLocation(_program, "Model");
            uView = GL.GetUniformLocation(_program, "View");
            uProjection = GL.GetUniformLocation(_program, "Projection");

            uLightPos = GL.GetUniformLocation(_program, "LightPos");
            uLightColor = GL.GetUniformLocation(_program, "LightColor");
            uViewPos = GL.GetUniformLocation(_program, "ViewPos");
            uObjectColor = GL.GetUniformLocation(_program, "ObjectColor");
            uLightMarkerFactor = GL.GetUniformLocation(_program, "LightMarkerFactor");
            uSpecularColor = GL.GetUniformLocation(_program, "SpecularColor");
            uShininess = GL.GetUniformLocation(_program, "shininess");

            uUseSpecular = GL.GetUniformLocation(_program, "UseSpecular");
            uUseCel = GL.GetUniformLocation(_program, "UseCelShading");
            uUseCartoon = GL.GetUniformLocation(_program, "UseCartoonCelShading");
            uUseMods = GL.GetUniformLocation(_program, "UseModifiers");

            uTwist = GL.GetUniformLocation(_program, "TwistAmt");
            uBulge = GL.GetUniformLocation(_program, "BulgeAmt");
            uBulgeRad = GL.GetUniformLocation(_program, "BulgeRadius");
            uShearXZ = GL.GetUniformLocation(_program, "ShearXZ");
            uDeformCenter = GL.GetUniformLocation(_program, "DeformCenter");

            uUseTexture = GL.GetUniformLocation(_program, "UseTexture");
            uUseNormalMap = GL.GetUniformLocation(_program, "UseNormalMap");
            uTexture1 = GL.GetUniformLocation(_program, "texture1");
            uNormalMap = GL.GetUniformLocation(_program, "normalMap");

            uHeightMap = GL.GetUniformLocation(_program, "heightMap");
            uHeightScale = GL.GetUniformLocation(_program, "heightScale");
            uUseHeightMap = GL.GetUniformLocation(_program, "UseHeightMap");

            uObjectID = GL.GetUniformLocation(_program, "ObjectID");
            uPickingMode = GL.GetUniformLocation(_program, "PickingMode");
        }

        private void InitUniformDefaults()
        {
            GL.Uniform3(uLightColor, LightColor);
            GL.Uniform3(uLightPos, LightPos);
            GL.Uniform3(uObjectColor, new Vector3(0.8f, 0.5f, 0.3f));
        }

        private void GetGrassUniformLocations()
        {
            GL.UseProgram(_grassProgram);

            // eksisterende uniforms
            gView = GL.GetUniformLocation(_grassProgram, "View");
            gProjection = GL.GetUniformLocation(_grassProgram, "Projection");

            gGrassDensity = GL.GetUniformLocation(_grassProgram, "grassDensity");
            gGrassHeight = GL.GetUniformLocation(_grassProgram, "grassHeight");
            gGrassWidth = GL.GetUniformLocation(_grassProgram, "grassWidth");

            gTime = GL.GetUniformLocation(_grassProgram, "time");
            gWindStrength = GL.GetUniformLocation(_grassProgram, "windStrength");
            gWindDir = GL.GetUniformLocation(_grassProgram, "windDir");

            gGrassTex = GL.GetUniformLocation(_grassProgram, "grassTex");

            // NYT: uniforms til vertex-shaderen (samme navne som i VertexSrc)
            gModel = GL.GetUniformLocation(_grassProgram, "Model");
            gUseHeightMap = GL.GetUniformLocation(_grassProgram, "UseHeightMap");
            gHeightMap = GL.GetUniformLocation(_grassProgram, "heightMap");
            gHeightScale = GL.GetUniformLocation(_grassProgram, "heightScale");
            gUseMods = GL.GetUniformLocation(_grassProgram, "UseModifiers");
            gTwist = GL.GetUniformLocation(_grassProgram, "TwistAmt");
            gBulge = GL.GetUniformLocation(_grassProgram, "BulgeAmt");
            gBulgeRad = GL.GetUniformLocation(_grassProgram, "BulgeRadius");
            gShearXZLoc = GL.GetUniformLocation(_grassProgram, "ShearXZ");
            gDeformCenterLoc = GL.GetUniformLocation(_grassProgram, "DeformCenter");
        }


        #endregion


        #region object picking

        public int PickObjectID(int mouseX, int mouseY, int width, int height)
        {
            GL.UseProgram(_program);
            GL.Uniform1(uPickingMode, 1);

            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            foreach (var obj in _objects)
            {
                Matrix4 model = Matrix4.CreateScale(obj.Scale) * obj.Transform;

                GL.UniformMatrix4(uModel, false, ref model);
                GL.Uniform1(uObjectID, obj.ObjectID);

                obj.Draw();
            }

            byte[] pixel = new byte[3];
            GL.ReadPixels(mouseX, height - mouseY, 1, 1,
                PixelFormat.Rgb, PixelType.UnsignedByte, pixel);

            GL.Uniform1(uPickingMode, 0);

            return pixel[0] + (pixel[1] << 8) + (pixel[2] << 16);
        }

        //søger i O(n) efter ID - overvej senere om det skal være O(1), når vi begynder med flere objekter (feks particles og fuldt dækket græsplæne eller whatever)
        public SceneObject GetObjectByID(int id) => _objects.FirstOrDefault(o => o.ObjectID == id);

        #endregion


        #region texture loading

        public static class TextureLoader
        {
            public static (int textureID, int width, int height) LoadTexture(string path)
            {
                using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(path);

                int width = image.Width;
                int height = image.Height;

                byte[] pixels = new byte[width * height * 4];
                image.CopyPixelDataTo(pixels);

                int texID = GL.GenTexture();
                GL.BindTexture(TextureTarget.Texture2D, texID);

                GL.TexImage2D(
                    TextureTarget.Texture2D,
                    0,
                    PixelInternalFormat.Rgba,
                    width,
                    height,
                    0,
                    PixelFormat.Rgba,
                    PixelType.UnsignedByte,
                    pixels);

                GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

                return (texID, width, height);
            }
        }


        public int LoadCubemap(string[] faces)
        {
            int texID = GL.GenTexture();
            GL.BindTexture(TextureTarget.TextureCubeMap, texID);

            for (int i = 0; i < faces.Length; i++)
            {
                using (var image = SixLabors.ImageSharp.Image.Load<Rgba32>(faces[i]))
                {
                    //image.Mutate(x => x.Flip(FlipMode.Vertical));

                    byte[] pixelData = new byte[image.Width * image.Height * 4];
                    image.CopyPixelDataTo(pixelData);

                    GL.TexImage2D(
                        TextureTarget.TextureCubeMapPositiveX + i,
                        0,
                        PixelInternalFormat.Rgba,
                        image.Width,
                        image.Height,
                        0,
                        PixelFormat.Rgba,
                        PixelType.UnsignedByte,
                        pixelData
                    );
                }
            }

            GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

            GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapR, (int)TextureWrapMode.ClampToEdge);

            return texID;
        }

        private void UploadObjectTextures(SceneObject obj)
        {
            GL.Uniform1(uUseTexture, obj.UseDiffuse ? 1 : 0);

            if (obj.UseDiffuse && obj.DiffuseTex >= 0)
            {
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.BindTexture(TextureTarget.Texture2D, obj.DiffuseTex);
                GL.Uniform1(uTexture1, 0);
            }

            GL.Uniform1(uUseNormalMap, obj.UseNormal ? 1 : 0);
            if (obj.UseNormal && obj.NormalTex >= 0)
            {
                GL.ActiveTexture(TextureUnit.Texture1);
                GL.BindTexture(TextureTarget.Texture2D, obj.NormalTex);
                GL.Uniform1(uNormalMap, 1);
            }

            if (obj.UseHeightMap && obj.HeightTex >= 0)
            {
                GL.ActiveTexture(TextureUnit.Texture2);
                GL.BindTexture(TextureTarget.Texture2D, obj.HeightTex);
                GL.Uniform1(uHeightMap, 2);
            }
        }





        public void SetDiffuseTexture(string path)
        {
            var (id, w, h) = TextureLoader.LoadTexture(path);
            DiffuseTex = id;
            UseTexture = true; 
        }

        public void SetGrassTexture(string path)
        {
            var (id, w, h) = TextureLoader.LoadTexture(path);
            _grassTex = id;
        }


        public void LoadHeightmapCPU(string path)
        {
            HeightmapCPU = SixLabors.ImageSharp.Image.Load<Rgba32>(path);
        }

        public float GetHeightCPU(int x, int y)
        {
            Rgba32 pixel = HeightmapCPU[x, y];
            return pixel.R / 255f;
        }


        #endregion


        #region heightmap CPU update

        public void UpdateHeightCPU(SceneObject obj, Image<Rgba32> heightmap, float heightScale)
        {
            int w = heightmap.Width;
            int h = heightmap.Height;

            heightmap.ProcessPixelRows(accessor =>
            {
                for (int z = 0; z < h; z++)
                {
                    var row = accessor.GetRowSpan(z);

                    for (int x = 0; x < w; x++)
                    {
                        int vertIndex = z * w + x;
                        int baseIndex = vertIndex * 17;

                        float height = row[x].R / 255f * heightScale;
                        obj.Vertices[baseIndex + 1] = height;
                    }
                }
            });
        }

        public void ApplyHeightCPU(SceneObject obj)
        {
            if (obj == null || HeightmapCPU == null)
                return;

            if (obj.Indices.Count != TerrainWidth * TerrainHeight * 6)
                return;

            UpdateHeightCPU(obj, HeightmapCPU, HeightScale);
            RecalculateNormals(obj);
            RecalculateTangents(obj);
            obj.UpdateVBO();
        }


        public void SetNormalMap(string path)
        {
            var (id, w, h) = TextureLoader.LoadTexture(path);
            _normalTex = id;
            UseNormalMap = true;
        }

        public void SetHeightMap(string path)
        {
            var (id, w, h) = TextureLoader.LoadTexture(path);
            _heightTex = id;
            UseHeightMap = true;
        }

        #endregion


        #region mesh helpers

        public void RecalculateNormals(SceneObject obj)
        {
            for (int i = 0; i < obj.Indices.Count; i += 3)
            {
                int i0 = obj.Indices[i];
                int i1 = obj.Indices[i + 1];
                int i2 = obj.Indices[i + 2];

                Vector3 p0 = GetPosition(obj, i0);
                Vector3 p1 = GetPosition(obj, i1);
                Vector3 p2 = GetPosition(obj, i2);

                Vector3 normal = Vector3.Cross(p1 - p0, p2 - p0).Normalized();

                WriteNormal(obj, i0, normal);
                WriteNormal(obj, i1, normal);
                WriteNormal(obj, i2, normal);
            }
        }

        public void RecalculateTangents(SceneObject obj)
        {
            for (int i = 0; i < obj.Vertices.Count; i += 17)
            {
                obj.Vertices[i + 11] = 0;
                obj.Vertices[i + 12] = 0;
                obj.Vertices[i + 13] = 0;
                obj.Vertices[i + 14] = 0;
                obj.Vertices[i + 15] = 0;
                obj.Vertices[i + 16] = 0;
            }

            for (int i = 0; i < obj.Indices.Count; i += 3)
            {
                int i0 = obj.Indices[i];
                int i1 = obj.Indices[i + 1];
                int i2 = obj.Indices[i + 2];

                Vector3 p0 = GetPosition(obj, i0);
                Vector3 p1 = GetPosition(obj, i1);
                Vector3 p2 = GetPosition(obj, i2);

                Vector2 uv0 = GetUV(obj, i0);
                Vector2 uv1 = GetUV(obj, i1);
                Vector2 uv2 = GetUV(obj, i2);

                Vector3 dp1 = p1 - p0;
                Vector3 dp2 = p2 - p0;
                Vector2 duv1 = uv1 - uv0;
                Vector2 duv2 = uv2 - uv0;

                float r = 1.0f / (duv1.X * duv2.Y - duv1.Y * duv2.X);

                Vector3 tangent = (dp1 * duv2.Y - dp2 * duv1.Y) * r;
                Vector3 bitangent = (dp2 * duv1.X - dp1 * duv2.X) * r;

                AddTangent(obj, i0, tangent, bitangent);
                AddTangent(obj, i1, tangent, bitangent);
                AddTangent(obj, i2, tangent, bitangent);
            }
        }

        private Vector3 GetPosition(SceneObject obj, int index)
        {
            int i = index * 17;
            return new Vector3(obj.Vertices[i], obj.Vertices[i + 1], obj.Vertices[i + 2]);
        }

        private Vector2 GetUV(SceneObject obj, int index)
        {
            int i = index * 17 + 6;
            return new Vector2(obj.Vertices[i], obj.Vertices[i + 1]);
        }

        private void WriteNormal(SceneObject obj, int index, Vector3 n)
        {
            int i = index * 17 + 8;
            obj.Vertices[i] = n.X;
            obj.Vertices[i + 1] = n.Y;
            obj.Vertices[i + 2] = n.Z;
        }

        private void AddTangent(SceneObject obj, int index, Vector3 t, Vector3 b)
        {
            int ti = index * 17 + 11;

            obj.Vertices[ti] += t.X;
            obj.Vertices[ti + 1] += t.Y;
            obj.Vertices[ti + 2] += t.Z;

            obj.Vertices[ti + 3] += b.X;
            obj.Vertices[ti + 4] += b.Y;
            obj.Vertices[ti + 5] += b.Z;
        }



        #endregion


        #region object management

        public void ClearTextures()
        {
            if (_diffuseTex >= 0)
            {
                GL.DeleteTexture(_diffuseTex);
                _diffuseTex = -1;
            }

            if (_normalTex >= 0)
            {
                GL.DeleteTexture(_normalTex);
                _normalTex = -1;
            }

            if (_heightTex >= 0)
            {
                GL.DeleteTexture(_heightTex);
                _heightTex = -1;
            }

            UseTexture = false;
            UseNormalMap = false;
            UseHeightMap = false;
        }


        public SceneObject CreateObject(List<float> verts, List<int> inds)
        {
            var obj = new SceneObject(verts, inds, _nextID++);
            _objects.Add(obj);
            return obj;
        }

        public SceneObject CreateObject(List<float> verts, List<int> inds, PrimitiveType type)
        {
            var obj = new SceneObject(verts, inds, type, _nextID++);
            _objects.Add(obj);
            return obj;
        }

        public void AddObject(SceneObject obj) => _objects.Add(obj);

        public void RemoveObject(SceneObject obj)
        {
            if (obj != null)
                _objects.Remove(obj);
        }

        public void ClearObjects() => _objects.Clear();

        #endregion


        #region skybox

        //skybox vertices
        private readonly float[] _skyboxVertices = {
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



        private void SetupSkyboxBuffers()
        {
            _skyboxVAO = GL.GenVertexArray();
            _skyboxVBO = GL.GenBuffer();

            GL.BindVertexArray(_skyboxVAO);

            GL.BindBuffer(BufferTarget.ArrayBuffer, _skyboxVBO);
            GL.BufferData(BufferTarget.ArrayBuffer,
                          _skyboxVertices.Length * sizeof(float),
                          _skyboxVertices,
                          BufferUsageHint.StaticDraw);

            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(
                0,                  
                3,                  
                VertexAttribPointerType.Float,
                false,
                3 * sizeof(float), 
                0
            );

            GL.BindVertexArray(0);
        }


        //render skybox - sørg for depthfunc er sat korrekt
        private void RenderSkybox(Camera camera)
        {
            if (_skyboxCubemap < 0)
                return;

            GL.DepthFunc(DepthFunction.Lequal);
            GL.DepthMask(false);   

            GL.UseProgram(_skyboxProgram);

            Matrix4 view = camera.GetViewMatrix();
            view.Row3.X = 0;
            view.Row3.Y = 0;
            view.Row3.Z = 0;

            Matrix4 projection = camera.GetProjectionMatrix();

            GL.UniformMatrix4(_uSkyboxView, false, ref view);
            GL.UniformMatrix4(_uSkyboxProjection, false, ref projection);

            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.TextureCubeMap, _skyboxCubemap);

            GL.BindVertexArray(_skyboxVAO);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 36);
            GL.BindVertexArray(0);

            GL.BindVertexArray(0);
            GL.DepthMask(true);               
            GL.DepthFunc(DepthFunction.Less); 
        }


        public void SetSkybox(string[] faces)
        {
            _skyboxCubemap = LoadCubemap(faces);
        }





        #endregion 

    }
}
