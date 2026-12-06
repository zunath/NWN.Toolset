using System.Numerics;
using Silk.NET.OpenGL;

namespace Nwn.Toolset.Avalonia.Areas
{
    /// <summary>
    /// Owns the GL objects of the shadow pass: a 2048 depth texture, the framebuffer that renders
    /// into it, and the depth-only program. The viewport drives it; it knows nothing about scenes.
    /// </summary>
    /// <remarks>
    /// Everything fails soft. A context that cannot compile the shaders or complete the
    /// framebuffer leaves <see cref="IsAvailable"/> false and the viewport simply draws without
    /// shadows; nothing here throws into the render loop.
    /// </remarks>
    internal sealed class ShadowMapRenderer
    {
        /// <summary>Shadow map edge in texels.</summary>
        public const int MapSize = 2048;

        /// <summary>Texture unit the main shader reads the map from (0-7 belong to material maps).</summary>
        public const int TextureUnitIndex = 8;

        private readonly Dictionary<string, int> _locations = new();
        private uint _framebuffer;
        private uint _depthTexture;
        private uint _program;
        private int _savedFramebuffer;
        private readonly int[] _savedViewport = new int[4];

        /// <summary>True once <see cref="TryInitialize"/> built a complete target and program.</summary>
        public bool IsAvailable { get; private set; }

        /// <summary>The depth texture the main pass samples.</summary>
        public uint DepthTexture => _depthTexture;

        /// <summary>
        /// Builds the program and target. Returns false (and leaves the renderer unavailable) when
        /// the context lacks a needed feature; the failure is deliberately silent because
        /// "no shadows" is a complete, valid way to draw.
        /// </summary>
        public bool TryInitialize(GL gl, bool isOpenGles)
        {
            ArgumentNullException.ThrowIfNull(gl);
            Dispose(gl);

            try
            {
                var preamble = isOpenGles ? "#version 300 es\nprecision highp float;\n" : "#version 330 core\n";
                if (!BuildProgram(gl, preamble) || !BuildTarget(gl))
                {
                    Dispose(gl);
                    return false;
                }

                IsAvailable = true;
                return true;
            }
            catch (Exception)
            {
                Dispose(gl);
                return false;
            }
        }

        /// <summary>
        /// Binds the shadow target and clears it, saving the framebuffer and viewport to put back
        /// in <see cref="End"/>. Leaves the depth-only program current.
        /// </summary>
        public unsafe void Begin(GL gl, in AreaShadowFit fit)
        {
            gl.GetInteger(GetPName.DrawFramebufferBinding, out _savedFramebuffer);
            fixed (int* viewport = _savedViewport)
                gl.GetInteger(GetPName.Viewport, viewport);

            gl.BindFramebuffer(FramebufferTarget.Framebuffer, _framebuffer);
            gl.Viewport(0, 0, MapSize, MapSize);
            gl.ColorMask(false, false, false, false);
            gl.DepthMask(true);
            gl.Enable(EnableCap.DepthTest);
            gl.DepthFunc(DepthFunction.Less);
            gl.Disable(EnableCap.CullFace);
            gl.Disable(EnableCap.Blend);
            gl.Clear((uint)ClearBufferMask.DepthBufferBit);
            gl.Enable(EnableCap.PolygonOffsetFill);
            gl.PolygonOffset(1.1f, 4f);

            gl.UseProgram(_program);
            SetMatrix(gl, "lightViewProjection", fit.LightViewProjection);
            SetInt(gl, "diffuseTexture", 0);
            SetBool(gl, "hasCutout", false);
        }

        /// <summary>Puts the framebuffer, viewport and colour mask back as <see cref="Begin"/> found them.</summary>
        public void End(GL gl)
        {
            gl.Disable(EnableCap.PolygonOffsetFill);
            gl.ColorMask(true, true, true, true);
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, (uint)Math.Max(0, _savedFramebuffer));
            gl.Viewport(_savedViewport[0], _savedViewport[1], (uint)_savedViewport[2], (uint)_savedViewport[3]);
        }

        /// <summary>Sets the model matrix for the next draw, in the main pass's row-vector convention.</summary>
        public void SetModel(GL gl, Matrix4x4 model) => SetMatrix(gl, "model", model);

        /// <summary>Selects alpha-cutout sampling for the next draw (texture already bound to unit 0).</summary>
        public void SetCutout(GL gl, bool enabled, float cutoff)
        {
            SetBool(gl, "hasCutout", enabled);
            if (enabled)
                SetFloat(gl, "alphaCutoff", cutoff);
        }

        /// <summary>Releases every GL object; safe to call repeatedly and on a half-built renderer.</summary>
        public void Dispose(GL gl)
        {
            IsAvailable = false;
            _locations.Clear();
            try
            {
                if (_framebuffer != 0)
                    gl.DeleteFramebuffer(_framebuffer);
                if (_depthTexture != 0)
                    gl.DeleteTexture(_depthTexture);
                if (_program != 0)
                    gl.DeleteProgram(_program);
            }
            catch (Exception)
            {
                // The context may already be going away; there is nothing left to free in it.
            }

            _framebuffer = 0;
            _depthTexture = 0;
            _program = 0;
        }

        private bool BuildProgram(GL gl, string preamble)
        {
            var vertex = Compile(gl, ShaderType.VertexShader, preamble + AreaShadowShaders.VertexBody);
            var fragment = Compile(gl, ShaderType.FragmentShader, preamble + AreaShadowShaders.FragmentBody);
            if (vertex == 0 || fragment == 0)
            {
                if (vertex != 0)
                    gl.DeleteShader(vertex);
                if (fragment != 0)
                    gl.DeleteShader(fragment);
                return false;
            }

            _program = gl.CreateProgram();
            gl.AttachShader(_program, vertex);
            gl.AttachShader(_program, fragment);
            gl.LinkProgram(_program);
            gl.GetProgram(_program, ProgramPropertyARB.LinkStatus, out var linked);
            gl.DeleteShader(vertex);
            gl.DeleteShader(fragment);
            return linked != 0;
        }

        private static uint Compile(GL gl, ShaderType type, string source)
        {
            var shader = gl.CreateShader(type);
            gl.ShaderSource(shader, source);
            gl.CompileShader(shader);
            gl.GetShader(shader, ShaderParameterName.CompileStatus, out var status);
            if (status != 0)
                return shader;

            gl.DeleteShader(shader);
            return 0;
        }

        private unsafe bool BuildTarget(GL gl)
        {
            _depthTexture = gl.GenTexture();
            gl.BindTexture(TextureTarget.Texture2D, _depthTexture);
            gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.DepthComponent24, MapSize, MapSize, 0,
                PixelFormat.DepthComponent, PixelType.UnsignedInt, (void*)0);
            // Nearest and uncompared: the shader does its own filtering, which keeps this valid on
            // every driver that can sample a depth texture at all.
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
            gl.BindTexture(TextureTarget.Texture2D, 0);

            gl.GetInteger(GetPName.DrawFramebufferBinding, out var previous);
            _framebuffer = gl.GenFramebuffer();
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, _framebuffer);
            gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment,
                TextureTarget.Texture2D, _depthTexture, 0);
            var none = (GLEnum)0; // GL_NONE: depth only, no colour attachment
            gl.DrawBuffers(1, &none);
            gl.ReadBuffer(ReadBufferMode.None);
            var status = gl.CheckFramebufferStatus(FramebufferTarget.Framebuffer);
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, (uint)Math.Max(0, previous));
            return status == GLEnum.FramebufferComplete;
        }

        private int Location(GL gl, string name)
        {
            if (!_locations.TryGetValue(name, out var location))
            {
                location = gl.GetUniformLocation(_program, name);
                _locations[name] = location;
            }

            return location;
        }

        private void SetInt(GL gl, string name, int value)
        {
            if (Location(gl, name) is var location and >= 0)
                gl.Uniform1(location, value);
        }

        private void SetBool(GL gl, string name, bool value) => SetInt(gl, name, value ? 1 : 0);

        private void SetFloat(GL gl, string name, float value)
        {
            if (Location(gl, name) is var location and >= 0)
                gl.Uniform1(location, value);
        }

        private void SetMatrix(GL gl, string name, Matrix4x4 matrix)
        {
            var location = Location(gl, name);
            if (location < 0)
                return;

            // Row-vector System.Numerics matrices upload transposed so GLSL's M * v agrees.
            ReadOnlySpan<float> values = stackalloc float[16]
            {
                matrix.M11, matrix.M12, matrix.M13, matrix.M14,
                matrix.M21, matrix.M22, matrix.M23, matrix.M24,
                matrix.M31, matrix.M32, matrix.M33, matrix.M34,
                matrix.M41, matrix.M42, matrix.M43, matrix.M44
            };
            gl.UniformMatrix4(location, 1, false, values);
        }
    }
}
