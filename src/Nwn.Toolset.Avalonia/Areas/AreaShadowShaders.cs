namespace Nwn.Toolset.Avalonia.Areas
{
    /// <summary>GLSL for the shadow pass and the receiver-side lookup the main shader splices in.</summary>
    internal static class AreaShadowShaders
    {
        /// <summary>Depth-only vertex stage. The UVs ride along for the cutout test.</summary>
        public const string VertexBody = @"
layout (location = 0) in vec3 aPosition;
layout (location = 2) in vec2 aTexCoord;

out vec2 TexCoord;

uniform mat4 model;
uniform mat4 lightViewProjection;

void main()
{
    TexCoord = aTexCoord;
    gl_Position = lightViewProjection * model * vec4(aPosition, 1.0);
}
";

        /// <summary>
        /// Depth-only fragment stage. Only alpha-cutout meshes (foliage, grates) sample a texture,
        /// so a leaf casts the leaf's shape rather than its whole quad.
        /// </summary>
        public const string FragmentBody = @"
in vec2 TexCoord;

uniform sampler2D diffuseTexture;
uniform bool hasCutout;
uniform float alphaCutoff;

void main()
{
    if (hasCutout && texture(diffuseTexture, TexCoord).a < alphaCutoff)
        discard;
}
";

        /// <summary>
        /// Declarations spliced into the main fragment shader ahead of <c>main</c>. Unit 8 holds the
        /// depth map; <c>shadowsEnabled</c> is false for the whole frame when the pass did not run.
        /// </summary>
        public const string ReceiverDeclarations = @"
uniform bool shadowsEnabled;
uniform highp sampler2D shadowMap;
uniform mat4 shadowMatrix;
uniform float shadowStrength;
uniform float shadowTexelWorld;
uniform float shadowDepthPerMetre;
uniform float shadowMapSize;

// Fraction of the light reaching this fragment, 0..1. A 3x3 percentage-closer filter over a depth
// compared by hand (a plain depth texture, so ES 3.0 and desktop 3.3 behave the same). Two biases
// stop the map shadowing its own receivers: the lookup point is pushed out along the normal in
// proportion to the texel size (this is what keeps tile floors free of acne), and the compared
// depth is lowered by a slope-scaled amount (this is cheap enough in distance that nothing
// visibly detaches from its caster).
float ShadowVisibility(vec3 geometricNormal)
{
    if (!shadowsEnabled)
        return 1.0;

    // Lighting is two-sided here, so shadow the side the light actually reaches.
    vec3 n = dot(geometricNormal, lightDir) < 0.0 ? -geometricNormal : geometricNormal;
    float cosTheta = clamp(dot(n, lightDir), 0.0, 1.0);
    float sinTheta = sqrt(1.0 - cosTheta * cosTheta);
    float slope = min(sinTheta / max(cosTheta, 0.05), 6.0);

    vec4 clip = shadowMatrix * vec4(WorldPos + n * (shadowTexelWorld * 1.5 * sinTheta), 1.0);
    vec3 coord = clip.xyz / clip.w * 0.5 + 0.5;
    if (coord.x < 0.0 || coord.x > 1.0 || coord.y < 0.0 || coord.y > 1.0 || coord.z > 1.0)
        return 1.0;

    float bias = shadowTexelWorld * (0.5 + slope * 0.75) * shadowDepthPerMetre;
    float texel = 1.0 / shadowMapSize;
    float lit = 0.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float stored = texture(shadowMap, coord.xy + vec2(float(x), float(y)) * texel).r;
            lit += coord.z - bias <= stored ? 1.0 : 0.0;
        }
    }

    return lit / 9.0;
}
";
    }
}
