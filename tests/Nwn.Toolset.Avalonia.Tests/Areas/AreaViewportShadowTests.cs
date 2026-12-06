using System.Numerics;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Toolset.Avalonia.Areas;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas;

[TestClass]
public sealed class AreaViewportShadowTests
{
    private static readonly Vector3 TowardLight = Vector3.Normalize(new Vector3(0.35f, -0.5f, 0.8f));

    private static string MainFragmentShader() => (string)typeof(AreaViewportControl)
        .GetField("FragmentShaderBody", BindingFlags.NonPublic | BindingFlags.Static)!
        .GetRawConstantValue()!;

    [TestMethod]
    public void ShadowsAreOffByDefaultAndSurviveALoadAndSaveRoundTrip()
    {
        Assert.IsFalse(AreaViewportDisplaySettings.Default.ShowShadows);
        Assert.IsFalse(new AreaViewportDisplayOptions().ShowShadows);

        var persistence = new Persistence(new AreaViewportDisplaySettings(false, false, false, true) { ShowShadows = true });
        var options = new AreaViewportDisplayOptions(persistence);
        Assert.IsTrue(options.ShowShadows);
        Assert.AreEqual(0, persistence.Saved.Count);

        options.ShowShadows = false;
        Assert.AreEqual(1, persistence.Saved.Count);
        Assert.IsFalse(persistence.Saved[0].ShowShadows);
        Assert.IsTrue(persistence.Saved[0].ShowMaterialMaps);
    }

    [TestMethod]
    public async Task ApplyToPushesTheShadowSwitchOntoTheViewport()
    {
        var options = new AreaViewportDisplayOptions { ShowShadows = true };

        await GraphTestRuntime.RunAsync(() => new AreaViewportControl(), window =>
        {
            var viewport = (AreaViewportControl)window.Content!;
            Assert.IsFalse(viewport.ShowShadows);
            Assert.IsFalse(viewport.ShadowsSupported, "no GL context in a headless window");

            options.ApplyTo(viewport);

            Assert.IsTrue(viewport.ShowShadows);
            Assert.IsFalse(viewport.ShadowsActive);
        });
    }

    [TestMethod]
    public void MainShaderSplicesInTheReceiverLookupAndAppliesItToDirectLightOnly()
    {
        var shader = MainFragmentShader();

        StringAssert.Contains(shader, "float ShadowVisibility(vec3 geometricNormal)");
        StringAssert.Contains(shader, "uniform highp sampler2D shadowMap;");
        StringAssert.Contains(shader, "1.0 - shadowStrength * (1.0 - ShadowVisibility(normalize(Normal)))");
        StringAssert.Contains(shader, "ambientColor + diff * directLight * lightColor");
        Assert.IsTrue(shader.IndexOf("ShadowVisibility(vec3", StringComparison.Ordinal) <
                      shader.IndexOf("void main()", StringComparison.Ordinal),
            "the lookup must be declared before main");
    }

    [TestMethod]
    public void DepthProgramOnlyTransformsAndCutsOut()
    {
        StringAssert.Contains(AreaShadowShaders.VertexBody, "lightViewProjection * model");
        StringAssert.Contains(AreaShadowShaders.FragmentBody, "discard");
        Assert.IsFalse(AreaShadowShaders.FragmentBody.Contains("FragColor", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ACasterTowardTheLightIsNearerThanItsReceiverInTheMap()
    {
        var fit = AreaShadowFit.Create(new Vector3(0, 0, -3), new Vector3(320, 320, 30), TowardLight, 2048);
        var receiver = new Vector3(100, 100, 0);
        var caster = receiver + TowardLight * 6f;

        var onGround = fit.Project(receiver);
        var above = fit.Project(caster);

        Assert.IsNotNull(onGround);
        Assert.IsNotNull(above);
        // The caster shares the receiver's map texel (it sits on the light ray) but is nearer the light.
        Assert.AreEqual(onGround!.Value.X, above!.Value.X, 1e-4f);
        Assert.AreEqual(onGround.Value.Y, above.Value.Y, 1e-4f);
        Assert.IsTrue(above.Value.Z < onGround.Value.Z);
        Assert.AreEqual(6f * 0.5f / fit.DepthRangeMetres, onGround.Value.Z - above.Value.Z, 1e-4f,
            "depth difference equals metres * the shader's shadowDepthPerMetre");
    }

    [TestMethod]
    public void EveryRegionCornerLandsInsideTheMapAndTheDepthRangeReachesTowardTheLight()
    {
        var min = new Vector3(0, 0, -3);
        var max = new Vector3(320, 320, 30);
        var fit = AreaShadowFit.Create(min, max, TowardLight, 2048);

        foreach (var x in new[] { min.X, max.X })
        foreach (var y in new[] { min.Y, max.Y })
        foreach (var z in new[] { min.Z, max.Z })
        {
            var uvz = fit.Project(new Vector3(x, y, z));
            Assert.IsNotNull(uvz, $"corner {x},{y},{z}");
            Assert.IsTrue(uvz!.Value.Z is >= 0f and <= 1f);
        }

        var tallCasterOutsideTheRegion = new Vector3(160, 160, 30) + TowardLight * 100f;
        Assert.IsTrue(fit.Project(tallCasterOutsideTheRegion)!.Value.Z >= 0f,
            "casters up to the reach distance toward the light are not clipped away");
    }

    [TestMethod]
    public void AThirtyTwoTileAreaGetsAUsableTexelAndZoomingInGetsFiner()
    {
        var whole = AreaShadowFit.Create(new Vector3(0, 0, -3), new Vector3(320, 320, 30), TowardLight, 2048);
        var (min, max) = AreaShadowFit.VisibleRegion(new Vector3(60, 60, 0), 40f,
            new Vector3(0, 0, -3), new Vector3(320, 320, 30));
        var zoomed = AreaShadowFit.Create(min, max, TowardLight, 2048);

        Assert.IsTrue(whole.WorldMetresPerTexel < 0.25f, $"whole area texel {whole.WorldMetresPerTexel} m");
        Assert.IsTrue(zoomed.WorldMetresPerTexel < whole.WorldMetresPerTexel / 3f);
        Assert.AreEqual(new Vector3(20, 20, -3), min);
        Assert.AreEqual(new Vector3(100, 100, 30), max);
    }

    [TestMethod]
    public void OrbitingAndSmallPansKeepTheMapButWalkingOutOrZoomingInRefitIt()
    {
        var areaMin = new Vector3(0, 0, -3);
        var areaMax = new Vector3(320, 320, 30);
        var covered = AreaShadowFit.VisibleRegion(new Vector3(160, 160, 0), 60f * 1.25f, areaMin, areaMax);

        Assert.IsTrue(AreaShadowFit.CoversWithoutRefit(covered,
            AreaShadowFit.VisibleRegion(new Vector3(160, 160, 0), 60f, areaMin, areaMax)), "orbit: same region");
        Assert.IsTrue(AreaShadowFit.CoversWithoutRefit(covered,
            AreaShadowFit.VisibleRegion(new Vector3(170, 160, 0), 60f, areaMin, areaMax)), "small pan");
        Assert.IsFalse(AreaShadowFit.CoversWithoutRefit(covered,
            AreaShadowFit.VisibleRegion(new Vector3(260, 160, 0), 60f, areaMin, areaMax)), "walked out");
        Assert.IsFalse(AreaShadowFit.CoversWithoutRefit(covered,
            AreaShadowFit.VisibleRegion(new Vector3(160, 160, 0), 10f, areaMin, areaMax)), "zoomed far in");
    }

    [TestMethod]
    public void BoxesBesideTheLightRectangleAreCulledAndOnesInsideAreKept()
    {
        var fit = AreaShadowFit.Create(new Vector3(0, 0, -3), new Vector3(100, 100, 30), TowardLight, 2048);

        Assert.IsFalse(fit.IsOutsideLightRectangle(new Vector3(40, 40, 0), new Vector3(50, 50, 5)));
        Assert.IsTrue(fit.IsOutsideLightRectangle(new Vector3(900, 900, 0), new Vector3(910, 910, 5)));
    }

    private sealed class Persistence : IAreaViewportDisplayPersistence
    {
        private readonly AreaViewportDisplaySettings _stored;

        public Persistence(AreaViewportDisplaySettings stored) => _stored = stored;

        public List<AreaViewportDisplaySettings> Saved { get; } = [];

        public AreaViewportDisplaySettings Load() => _stored;

        public void Save(AreaViewportDisplaySettings settings) => Saved.Add(settings);
    }
}
