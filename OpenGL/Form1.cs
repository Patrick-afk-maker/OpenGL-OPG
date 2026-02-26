using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualBasic.Devices;
using OpenGL.Render;
using OpenTK;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;


namespace OpenGL
{

    public partial class Form1 : Form
    {


        #region definitioner 

        private int _shaderProgram;
        private int _vao;
        private int _vbo;

        private Camera _camera;
        private MeshGenerator _meshGen;
        private SceneManager _scene;

        private SceneObject _activeObject;

        private Vector2 _lastMousePos;
        private bool _mouseHeld;

        private Matrix4 _model = Matrix4.Identity;

        private Vector3 _baseLightColor = new Vector3(1f, 1f, 1f);


        #endregion 


        public Form1()
        {
            InitializeComponent();

            this.Size = new Size(1600, 900);
            this.StartPosition = FormStartPosition.CenterScreen;

            glControl1.Dock = DockStyle.Fill;

            this.Shown += (s, e) => Gl_Resize(null, EventArgs.Empty);


            glControl1.Load += Gl_Load;
            glControl1.Resize += Gl_Resize;
            glControl1.Paint += Gl_Paint;

            glControl1.MouseDown += GlControl1_MouseDown;
            glControl1.MouseUp += GlControl1_MouseUp;
            glControl1.MouseMove += GlControl1_MouseMove;
            glControl1.MouseWheel += GlControl1_MouseWheel;

            #region UI

            var panel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 260,
                BackColor = Color.FromArgb(15, 15, 20),
                Padding = new Padding(10)
            };
            Controls.Add(panel);

            //style
            Color accent = Color.FromArgb(0, 255, 200);
            Font titleFont = new Font("Segoe UI", 10, FontStyle.Bold);

            var lblHeader = new Label
            {
                Text = "SC3NE C0NTROL",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = accent,
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter
            };
            panel.Controls.Add(lblHeader);

            var content = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            panel.Controls.Add(content);

            FlowLayoutPanel AddCollapsibleSection(string title)
            {
                var btn = new Button
                {
                    Text = title,
                    Width = 220,
                    Height = 28,
                    BackColor = Color.FromArgb(35, 35, 50),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                btn.FlatAppearance.BorderSize = 0;
                content.Controls.Add(btn);

                var section = new FlowLayoutPanel
                {
                    Width = 220,
                    AutoSize = true,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    Visible = false
                };
                content.Controls.Add(section);

                btn.Click += (s, e) =>
                {
                    section.Visible = !section.Visible;
                };

                return section;
            }

            TrackBar AddSliderToPanel(FlowLayoutPanel parent, string text, float min, float max, float value, EventHandler onScroll)
            {
                var lbl = new Label
                {
                    Text = $"{text}: {value:0.00}",
                    ForeColor = Color.White,
                    Width = 220
                };
                parent.Controls.Add(lbl);

                var slider = new TrackBar
                {
                    Minimum = (int)(min * 100),
                    Maximum = (int)(max * 100),
                    Value = (int)(value * 100),
                    TickFrequency = 10,
                    Width = 220
                };

                slider.Scroll += (s, e) =>
                {
                    lbl.Text = $"{text}: {slider.Value / 100f:0.00}";
                    onScroll(s, e);
                };

                parent.Controls.Add(slider);
                return slider;
            }

            var lblTextures = new Label
            {
                Text = "TEXTURES",
                Font = titleFont,
                ForeColor = accent,
                Width = 220,
                Margin = new Padding(0, 10, 0, 5)
            };
            content.Controls.Add(lblTextures);

            var btnHelp = new Button
            {
                Text = "Help",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnHelp.FlatAppearance.BorderSize = 0;
            content.Controls.Add(btnHelp);

            btnHelp.Click += (s, e) =>
            {
                new HelpForm().Show();
            };

            //diffuse Map
            var btnLoadDiffuse = new Button
            {
                Text = "Load Diffuse Texture",
                Width = 220,
                Height = 30,
                BackColor = Color.FromArgb(0, 120, 100),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnLoadDiffuse.FlatAppearance.BorderSize = 0;
            content.Controls.Add(btnLoadDiffuse);

            //normal Map
            var btnLoadNormal = new Button
            {
                Text = "Load Normal Map",
                Width = 220,
                Height = 30,
                BackColor = Color.FromArgb(0, 100, 160),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnLoadNormal.FlatAppearance.BorderSize = 0;
            content.Controls.Add(btnLoadNormal);

            //terrain section
            var terrainSection = AddCollapsibleSection("Terrain");

            var btnLoadSkybox = new Button
            {
                Text = "Load Skybox",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(80, 120, 160),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnLoadSkybox.FlatAppearance.BorderSize = 0;
            terrainSection.Controls.Add(btnLoadSkybox);


            var btnTerrain = new Button
            {
                Text = "Load Terrain Heightmap",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(60, 100, 60),
                ForeColor = Color.White
            };
            terrainSection.Controls.Add(btnTerrain);

            var sldHeightScale = AddSliderToPanel(
                 terrainSection,
                 "Height Scale",
                 0f, 10f, 5f,
                 (s, e) =>
                 {
                     _scene.HeightScale = ((TrackBar)s).Value / 100f;

                     if (_scene.UseCPUHeight && _activeObject != null && _activeObject.UseHeightMap)
                     {
                         _scene.UpdateHeightCPU(_activeObject, _scene.HeightmapCPU, _scene.HeightScale);
                         _scene.RecalculateNormals(_activeObject);
                         _scene.RecalculateTangents(_activeObject);

                         _activeObject.UpdateVBO();
                     }
                     glControl1.Invalidate();
                 }
             );


            //CPU heightmap checkboxen
            var chkCPUHeight = new CheckBox
            {
                Text = "Use CPU Height",
                ForeColor = Color.White,
                Checked = false,  
                Width = 220
            };

            terrainSection.Controls.Add(chkCPUHeight);

            chkCPUHeight.CheckedChanged += (s, e2) =>
            {
                if (_scene == null)
                    return;

                _scene.UseCPUHeight = chkCPUHeight.Checked;

                if (_activeObject != null && _activeObject.UseHeightMap)
                {
                    if (_scene.UseCPUHeight)
                    {
                        _scene.ApplyHeightCPU(_activeObject);
                    }
                }

                glControl1.Invalidate();
            };

            //Grass controls (simpel version)
            var chkUseGrass = new CheckBox
            {
                Text = "Enable Grass",
                ForeColor = Color.White,
                Checked = false,
                Width = 220
            };
            terrainSection.Controls.Add(chkUseGrass);

            chkUseGrass.CheckedChanged += (s, e2) =>
            {
                if (_scene == null) return;
                _scene.UseGrassGeometry = chkUseGrass.Checked;
                glControl1.Invalidate();
            };

            var sldGrassDensity = AddSliderToPanel(
                terrainSection,
                "Grass Density",
                0f, 1f, 0.3f,
                (s, e2) =>
                {
                    if (_scene == null) return;
                    _scene.GrassDensity = ((TrackBar)s).Value / 100f;
                    glControl1.Invalidate();
                });

            var sldGrassSize = AddSliderToPanel(
                terrainSection,
                "Grass Size",
                0.1f, 3f, 1f,
                (s, e2) =>
                {
                    if (_scene == null) return;
                    _scene.GrassScale = ((TrackBar)s).Value / 100f;
                    glControl1.Invalidate();
                });



            // Vindretning X (horisontal komponent i X-retning)
            var sldWindDirX = AddSliderToPanel(
                terrainSection,
                "Wind Dir X",
                -1f, 1f, 0f,
                (s, e2) =>
                {
                    if (_scene == null) return;
                    var dir = _scene.GlobalWindDir;
                    dir.X = ((TrackBar)s).Value / 100f;   // -1 .. 1
                    _scene.GlobalWindDir = dir;
                    glControl1.Invalidate();
                });

            // Vindretning Z (horisontal komponent i Z-retning)
            var sldWindDirZ = AddSliderToPanel(
                terrainSection,
                "Wind Dir Z",
                -1f, 1f, 1f,
                (s, e2) =>
                {
                    if (_scene == null) return;
                    var dir = _scene.GlobalWindDir;
                    dir.Y = ((TrackBar)s).Value / 100f;   // -1 .. 1  (bruges som Z i shaderen)
                    _scene.GlobalWindDir = dir;
                    glControl1.Invalidate();
                });



            // Grass texture (TGA, PNG, osv.)
            var btnGrassTex = new Button
            {
                Text = "Load Grass Texture",
                Width = 220,
                Height = 30,
                BackColor = Color.FromArgb(40, 120, 40),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnGrassTex.FlatAppearance.BorderSize = 0;
            terrainSection.Controls.Add(btnGrassTex);

            btnGrassTex.Click += (s, e2) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.tga";
                    dlg.Title = "Select Grass Texture";

                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();
                        _scene.SetGrassTexture(dlg.FileName);
                        glControl1.Invalidate();
                    }
                }
            };




            var shapeSection = AddCollapsibleSection("Shapes");

            var lblShape = new Label
            {
                Text = "Select Shape:",
                ForeColor = accent,
                Font = titleFont,
                Width = 220
            };
            shapeSection.Controls.Add(lblShape);

            var cmbShapes = new ComboBox
            {
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(30, 30, 40),
                ForeColor = Color.White
            };
            cmbShapes.Items.AddRange(new object[]
            {
                "Triangle",
                "Quad",
                "Box",
                "Plane",
                "Subdivided Box",
                "Sphere",
                "Cylinder",
                "Terrain"
            });
            cmbShapes.SelectedIndex = 0;
            shapeSection.Controls.Add(cmbShapes);

            var btnAddShape = new Button
            {
                Text = "Add Shape",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(0, 180, 150),
                ForeColor = Color.White
            };
            shapeSection.Controls.Add(btnAddShape);

            //OBJ Loader
            var btnLoadObj = new Button
            {
                Text = "Load OBJ Model",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(80, 80, 120),
                ForeColor = Color.White
            };
            shapeSection.Controls.Add(btnLoadObj);


            var modSection = AddCollapsibleSection("Modifiers");

            var sldTwist = AddSliderToPanel(modSection, "Twist", -3, 3, 0, (s, e) =>
            {
                _scene.TwistAmt = ((TrackBar)s).Value / 100f;
                glControl1.Invalidate();
            });

            var sldBulge = AddSliderToPanel(modSection, "Bulge", -2, 2, 0, (s, e) =>
            {
                _scene.BulgeAmt = ((TrackBar)s).Value / 100f;
                glControl1.Invalidate();
            });

            var sldBulgeRad = AddSliderToPanel(modSection, "Bulge Radius", 0, 5, 0, (s, e) =>
            {
                _scene.BulgeRadius = ((TrackBar)s).Value / 100f;
                glControl1.Invalidate();
            });

            modSection.Controls.Add(new Label
            {
                Text = "Shear XZ:",
                ForeColor = Color.White,
                Width = 220
            });

            var sldShearX = AddSliderToPanel(modSection, "Shear X", -2, 2, 0, (s, e) =>
            {
                var sh = _scene.ShearXZ;
                sh.X = ((TrackBar)s).Value / 100f;
                _scene.ShearXZ = sh;
                glControl1.Invalidate();
            });

            var sldShearZ = AddSliderToPanel(modSection, "Shear Z", -2, 2, 0, (s, e) =>
            {
                var sh = _scene.ShearXZ;
                sh.Y = ((TrackBar)s).Value / 100f;
                _scene.ShearXZ = sh;
                glControl1.Invalidate();
            });

            var chkUseMods = new CheckBox
            {
                Text = "Enable Modifiers",
                ForeColor = Color.White,
                Checked = false,
                Width = 220
            };
            chkUseMods.CheckedChanged += (s, e) =>
            {
                _scene.UseModifiers = chkUseMods.Checked;
                glControl1.Invalidate();
            };
            modSection.Controls.Add(chkUseMods);


            var lighting = AddCollapsibleSection("Lighting");

            var sldLightX = AddSliderToPanel(lighting, "Light X", -10, 10, 5, (s, e) =>
            {
                var p = _scene.LightPos;
                p.X = ((TrackBar)s).Value / 100f;
                _scene.LightPos = p;
                glControl1.Invalidate();
            });

            var sldLightY = AddSliderToPanel(lighting, "Light Y", -10, 10, 5, (s, e) =>
            {
                var p = _scene.LightPos;
                p.Y = ((TrackBar)s).Value / 100f;
                _scene.LightPos = p;
                glControl1.Invalidate();
            });

            var sldLightZ = AddSliderToPanel(lighting, "Light Z", -10, 10, 5, (s, e) =>
            {
                var p = _scene.LightPos;
                p.Z = ((TrackBar)s).Value / 100f;
                _scene.LightPos = p;
                glControl1.Invalidate();
            });

            var sldLightIntensity = AddSliderToPanel(lighting, "Light Intensity", 0f, 3f, 1f, (s, e) =>
            {
                float intensity = ((TrackBar)s).Value / 100f;
                _scene.LightColor = _baseLightColor * intensity;
                glControl1.Invalidate();
            });

            var btnLightColor = new Button
            {
                Text = "Choose Light Color",
                Width = 220,
                Height = 30,
                BackColor = Color.FromArgb(100, 100, 160),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnLightColor.FlatAppearance.BorderSize = 0;
            btnLightColor.Click += BtnLightColor_Click;
            lighting.Controls.Add(btnLightColor);

            var sldSpec = AddSliderToPanel(lighting, "Specular Strength", 0f, 3f, 1f, (s, e) =>
            {
                float spec = ((TrackBar)s).Value / 100f;
                _scene.SpecularColor = new Vector3(spec, spec, spec);
                glControl1.Invalidate();
            });

            // Debug / Geometry Shader sektion
            var debugSection = AddCollapsibleSection("Debug / GS");

            var chkWireframeGS = new CheckBox
            {
                Text = "Wireframe (Geometry Shader)",
                ForeColor = Color.White,
                Width = 220
            };
            chkWireframeGS.CheckedChanged += (s, e) =>
            {
                if (_scene == null) return;
                _scene.ShowWireframe = chkWireframeGS.Checked;
                glControl1.Invalidate();
            };
            debugSection.Controls.Add(chkWireframeGS);

            var chkNormalsGS = new CheckBox
            {
                Text = "Show Vertex Normals (GS)",
                ForeColor = Color.White,
                Width = 220
            };
            chkNormalsGS.CheckedChanged += (s, e) =>
            {
                if (_scene == null) return;
                _scene.ShowNormals = chkNormalsGS.Checked;
                glControl1.Invalidate();
            };
            debugSection.Controls.Add(chkNormalsGS);

            var chkSpecular = new CheckBox
            {
                Text = "Enable Specular",
                ForeColor = Color.White,
                Checked = true,
                Width = 220
            };
            chkSpecular.CheckedChanged += (s, e) =>
            {
                _scene.UseSpecular = chkSpecular.Checked;
                glControl1.Invalidate();
            };
            lighting.Controls.Add(chkSpecular);

            var chkCel = new CheckBox { Text = "Cel Shading", ForeColor = Color.White, Width = 220 };
            chkCel.CheckedChanged += (s, e) =>
            {
                _scene.UseCelShading = chkCel.Checked;
                glControl1.Invalidate();
            };
            lighting.Controls.Add(chkCel);

            var chkCartoon = new CheckBox { Text = "Cartoon Outline", ForeColor = Color.White, Width = 220 };
            chkCartoon.CheckedChanged += (s, e) =>
            {
                _scene.UseCartoonCelShading = chkCartoon.Checked;
                glControl1.Invalidate();
            };
            lighting.Controls.Add(chkCartoon);

            var chkGrid = new CheckBox
            {
                Text = "Show Grid",
                ForeColor = Color.White,
                Checked = false,
                Width = 220
            };
            content.Controls.Add(chkGrid);

            chkGrid.CheckedChanged += (s, e) =>
            {
                _scene.UseGrid = chkGrid.Checked;
                glControl1.Invalidate();
            };

            //clear texture
            var btnClearTextures = new Button
            {
                Text = "Clear Textures",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(120, 0, 0),
                ForeColor = Color.White
            };
            content.Controls.Add(btnClearTextures);

            btnClearTextures.Click += (s, e) =>
            {
                glControl1.MakeCurrent();
                _scene.ClearTextures(); 
                glControl1.Invalidate();
            };

            //clear objects
            var btnClearObjects = new Button
            {
                Text = "Clear Objects",
                Width = 220,
                Height = 35,
                BackColor = Color.FromArgb(180, 0, 0),
                ForeColor = Color.White
            };
            content.Controls.Add(btnClearObjects);

            btnClearObjects.Click += (s, e) =>
            {
                glControl1.MakeCurrent();

                _scene.ClearObjects();
                _activeObject = null;
                _scene.SelectedObject = null;
                glControl1.Invalidate();

            };

            //skybox
            btnLoadSkybox.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Vælg en mappe der indeholder de 6 skybox TGA-filer";

                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();

                        string folder = dlg.SelectedPath;

                        string[] faces =
                        {
                            Path.Combine(folder, "skybox_0_right.tga"),   // +X
                            Path.Combine(folder, "skybox_1_left.tga"),    // -X
                            Path.Combine(folder, "skybox_3_top.tga"),     // +Y
                            Path.Combine(folder, "skybox_2_bottom.tga"),  // -Y
                            Path.Combine(folder, "skybox_4_front.tga"),   // +Z  
                            Path.Combine(folder, "skybox_5_back.tga")     // -Z  
                        };


                        _scene.SetSkybox(faces);

                        glControl1.Invalidate();
                    }
                }
            };


            //OBJLoader
            btnLoadObj.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Wavefront OBJ (*.obj)|*.obj";
                    dlg.Title = "Select OBJ Model";
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();
                        try
                        {
                            var (verts, inds) = OBJLoader.Load(dlg.FileName);
                            _scene.ClearObjects();
                            _activeObject = _scene.CreateObject(verts, inds);

                            _scene.AddObject(_activeObject);

                            _scene.UseHeightMap = false;
                            _activeObject.UseHeightMap = false;

                            glControl1.Invalidate();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error loading OBJ: {ex.Message}", "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            };

            //diffuse texture
            btnLoadDiffuse.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.tga;*bmp";
                    dlg.Title = "Select Diffuse Texture";
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();
                        if (_activeObject != null)
                        {
                            var (id, w, h) = SceneManager.TextureLoader.LoadTexture(dlg.FileName);
                            _activeObject.DiffuseTex = id;
                            _activeObject.UseDiffuse = true;
                        }

                        glControl1.Invalidate();
                    }
                }
            };

            //normal map
            btnLoadNormal.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.tga;*.bmp";
                    dlg.Title = "Select Normal Map";
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();
                        if (_activeObject != null)
                        {
                            var (id, w, h) = SceneManager.TextureLoader.LoadTexture(dlg.FileName);
                            _activeObject.NormalTex = id;
                            _activeObject.UseNormal = true;
                        }

                        glControl1.Invalidate();
                    }
                }
            };


            //terrain heightmap 
            btnTerrain.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.tga";
                    dlg.Title = "Select Heightmap";

                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        glControl1.MakeCurrent();

                        _scene.LastHeightmapPath = dlg.FileName;

                        int terrainW = _scene.TerrainWidth;
                        int terrainH = _scene.TerrainHeight;


                        _meshGen ??= new MeshGenerator();

                        // CPU Heightmap
                        using (var src = SixLabors.ImageSharp.Image.Load<Rgba32>(dlg.FileName))
                        {
                            SixLabors.ImageSharp.Image<Rgba32> resized;

                            if (src.Width != terrainW || src.Height != terrainH)
                                resized = src.Clone(x => x.Resize(terrainW, terrainH));
                            else
                                resized = src.Clone();

                            _scene.HeightmapCPU?.Dispose();
                            _scene.HeightmapCPU = resized;
                        }

                        // GPU heightmap PER OBJECT
                        if (_activeObject == null)
                        {
                            var (verts, inds) = _meshGen.CreateTerrain(terrainW, terrainH, 10f);
                            _activeObject = _scene.CreateObject(verts, inds);

                            _scene.ClearObjects();
                            _scene.AddObject(_activeObject);
                        }

                        var (texID, w, h) = SceneManager.TextureLoader.LoadTexture(dlg.FileName);
                        _activeObject.HeightTex = texID;
                        _activeObject.UseHeightMap = true;
                        _activeObject.IsTerrain = true;

                        _scene.UseHeightMap = false;

                        if (_scene.UseCPUHeight)
                            _scene.ApplyHeightCPU(_activeObject);

                        glControl1.Invalidate();
                    }
                }
            };



            // Add Shape
            btnAddShape.Click += (s, e) =>
            {
                glControl1.MakeCurrent();
                _meshGen ??= new MeshGenerator();

                List<float> verts;
                List<int> inds;

                switch (cmbShapes.SelectedItem.ToString())
                {
                    case "Triangle":
                        (verts, inds) = _meshGen.CreateTriangle();
                        break;
                    case "Quad":
                        (verts, inds) = _meshGen.CreateQuad();
                        break;
                    case "Box":
                        (verts, inds) = _meshGen.CreateBox();
                        break;
                    case "Plane":
                        (verts, inds) = _meshGen.CreatePlane();
                        break;
                    case "Subdivided Box":
                        (verts, inds) = _meshGen.CreateSubdividedBox(1, 1, 1, 3, 3, 3);
                        break;
                    case "Sphere":
                        (verts, inds) = _meshGen.CreateSphere();
                        break;
                    case "Cylinder":
                        (verts, inds) = _meshGen.CreateCylinder();
                        break;
                    case "Terrain":
                        (verts, inds) = _meshGen.CreateTerrain(_scene.TerrainWidth, _scene.TerrainHeight, 10f);
                        break;
                    default:
                        (verts, inds) = _meshGen.CreateBox();
                        break;
                }

                //_scene.ClearObjects();
                _activeObject = _scene.CreateObject(verts, inds);

                _activeObject.UseHeightMap = false;
                _scene.UseHeightMap = false;

                glControl1.Invalidate();
            };

            this.Shown += (s, e) =>
            {
                new HelpForm().Show();
            };


            #endregion

        }


        private void Gl_Load(object sender, EventArgs e)
        {
            GL.ClearColor(Color.FromArgb(10, 30, 40));
            GL.Enable(EnableCap.DepthTest);


            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            GL.Enable(EnableCap.CullFace);
            GL.CullFace(CullFaceMode.Back);
            GL.FrontFace(FrontFaceDirection.Ccw);

            _camera = new Camera { Position = new Vector3(0, 1.5f, 5) };
            _scene = new SceneManager();

            _scene = new SceneManager();
            _scene.Initialize();
        }


        private void Gl_Resize(object sender, EventArgs e)
        {
            if (_camera == null)
                return;

            GL.Viewport(0, 0, glControl1.Width, glControl1.Height);

            _camera.AspectRatio = (float)glControl1.Width / glControl1.Height;
        }

        private void Gl_Paint(object sender, PaintEventArgs e)
        {
            glControl1.MakeCurrent();

            if (_camera == null || _scene == null)
                return;

            _scene.Render(_camera);  

            glControl1.SwapBuffers();
        }


        #region mouse og keyboard handling 

        private void GlControl1_MouseDown(object sender, MouseEventArgs e)
        {
            glControl1.Focus();
            glControl1.MakeCurrent();

            int id = _scene.PickObjectID(e.X, e.Y, glControl1.Width, glControl1.Height);

            _activeObject = _scene.GetObjectByID(id);
            _scene.SelectedObject = _activeObject;   

            glControl1.Invalidate();

            _mouseHeld = true;
            _lastMousePos = new Vector2(e.X, e.Y);
        }

        private void GlControl1_MouseUp(object sender, MouseEventArgs e)
        {
            _mouseHeld = false;
        }

        private void GlControl1_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_mouseHeld) return;

            glControl1.MakeCurrent();

            float deltaX = e.X - _lastMousePos.X;
            float deltaY = e.Y - _lastMousePos.Y;
            _lastMousePos = new Vector2(e.X, e.Y);


            const float sensitivity = 0.01f;
            _camera.Rotate(deltaX * sensitivity, -deltaY * sensitivity);

            glControl1.Invalidate();
        }

        private void GlControl1_MouseWheel(object sender, MouseEventArgs e)
        {
            _camera.Move(_camera.Front * (e.Delta > 0 ? 0.3f : -0.3f));
            glControl1.Invalidate();
        }


        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            const float moveSpeed = 0.2f;
            const float rotSpeed = 0.05f;
            bool changed = false;

            if (_activeObject != null)
            {
                switch (keyData)
                {

                    case Keys.W:
                        _activeObject.Transform *= Matrix4.CreateTranslation(0, 0, -moveSpeed);
                        changed = true;
                        break;
                    case Keys.S:
                        _activeObject.Transform *= Matrix4.CreateTranslation(0, 0, moveSpeed);
                        changed = true;
                        break;
                    case Keys.A:
                        _activeObject.Transform *= Matrix4.CreateTranslation(-moveSpeed, 0, 0);
                        changed = true;
                        break;
                    case Keys.D:
                        _activeObject.Transform *= Matrix4.CreateTranslation(moveSpeed, 0, 0);
                        changed = true;
                        break;
                    case Keys.Q:
                        _activeObject.Transform *= Matrix4.CreateTranslation(0, moveSpeed, 0);
                        changed = true;
                        break;
                    case Keys.E: 
                        _activeObject.Transform *= Matrix4.CreateTranslation(0, -moveSpeed, 0);
                        changed = true;
                        break;

                    case Keys.Left:
                        _activeObject.Transform = Matrix4.CreateRotationY(rotSpeed) * _activeObject.Transform;
                        changed = true;
                        break;
                    case Keys.Right:
                        _activeObject.Transform = Matrix4.CreateRotationY(-rotSpeed) * _activeObject.Transform;
                        changed = true;
                        break;
                    case Keys.Up:
                        _activeObject.Transform = Matrix4.CreateRotationX(-rotSpeed) * _activeObject.Transform;
                        changed = true;
                        break;
                    case Keys.Down:
                        _activeObject.Transform = Matrix4.CreateRotationX(rotSpeed) * _activeObject.Transform;
                        changed = true;
                        break;

                    case Keys.Delete:
                        if (_activeObject != null)
                        {
                            _scene.RemoveObject(_activeObject);
                            _activeObject = null;
                            _scene.SelectedObject = null;
                            changed = true;
                        }
                        break;


                        //scale
                    case Keys.Oemplus:
                    case Keys.Add:
                        _activeObject.Scale *= 1.1f;
                        changed = true;
                        break;

                    case Keys.OemMinus:
                    case Keys.Subtract:
                        _activeObject.Scale /= 1.1f;
                        changed = true;
                        break;

                    case Keys.R:
                        _activeObject.Scale = Vector3.One;
                        changed = true;
                        break;


                    case Keys.F1:
                        new HelpForm().Show();
                        return true;


                }
            }

            if (changed)
                glControl1.Invalidate();

            return changed || base.ProcessCmdKey(ref msg, keyData);
        }






        #endregion


        #region helpers



        private void BtnLightColor_Click(object sender, EventArgs e)
        {
            if (_scene == null)
                return;

            using (var colorDialog = new ColorDialog())
            {
                colorDialog.AllowFullOpen = true;
                colorDialog.FullOpen = true;
                colorDialog.AnyColor = true;
                colorDialog.SolidColorOnly = false;

                int r = (int)Math.Clamp(_scene.LightColor.X * 255f, 0f, 255f);
                int g = (int)Math.Clamp(_scene.LightColor.Y * 255f, 0f, 255f);
                int b = (int)Math.Clamp(_scene.LightColor.Z * 255f, 0f, 255f);

                colorDialog.Color = Color.FromArgb(r, g, b);

                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    var c = colorDialog.Color;

                    _scene.LightColor = new OpenTK.Mathematics.Vector3(
                        Math.Clamp(c.R / 255f, 0f, 1f),
                        Math.Clamp(c.G / 255f, 0f, 1f),
                        Math.Clamp(c.B / 255f, 0f, 1f));

                    _baseLightColor = _scene.LightColor;

                    if (sender is Button btn)
                    {
                        btn.BackColor = c;
                        btn.ForeColor = (c.GetBrightness() < 0.5f) ? Color.White : Color.Black;
                    }

                    glControl1.Invalidate();
                }
            }
        }

        private void CheckShaderCompile(int shader)
        {
            GL.GetShader(shader, ShaderParameter.CompileStatus, out int status);
            if (status == 0)
                throw new Exception(GL.GetShaderInfoLog(shader));
        }

        private void CheckProgramLink(int program)
        {
            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int status);
            if (status == 0)
                throw new Exception(GL.GetProgramInfoLog(program));
        }

        #endregion

    }
}
