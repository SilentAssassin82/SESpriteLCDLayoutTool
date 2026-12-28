using Microsoft.VisualStudio.TestTools.UnitTesting;
using SESpriteLCDLayoutTool.Services;

namespace SESpriteLCDLayoutTool.Tests
{
    [TestClass]
    public class CodeExecutorInstrumentationTests
    {
        [TestMethod]
        public void CompileForAnimation_ModSurfaceWithEmptyRigAndStaleWire_Succeeds()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
public class Repro : MySessionComponentBase
{
    // ──▶ RIG ◀──
    // No rig present on this layout — nothing to emit.
    // ──▶ END RIG ◀──

    public void Draw(IMyTextSurface surface)
    {
        using (var frame = surface.DrawFrame())
        {
            // ──▶ RIG WIRE ◀──
            AddRigSprites(frame, _rigTime);
            // ──▶ END RIG WIRE ◀──
            frame.Add(new MySprite());
        }
    }
}";

            using (var context = CodeExecutor.CompileForAnimation(script, "Draw(surface)"))
            {
                Assert.IsNotNull(context);
                Assert.AreEqual(ScriptType.ModSurface, context.ScriptType);
            }
        }

        [TestMethod]
        public void CompileForAnimation_ModSurfaceWithParenthesizedSpriteInitializer_Succeeds()
        {
            const string script = @"
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
using VRageMath;
public class Repro : MySessionComponentBase
{
    public void Draw(IMyTextSurface surface)
    {
        MyAPIGateway.Utilities.ShowNotification(""Compiling mod script"", 5000, ""White"");
        using (var frame = surface.DrawFrame())
        {
            frame.Add(new MySprite() {
                Type = SpriteType.TEXTURE,
                Data = ""Circle"",
                Position = Vector2.Zero,
                Size = new Vector2(10, 10)
            });
        }
    }
}";

            using (var context = CodeExecutor.CompileForAnimation(script, "Draw(surface)"))
            {
                Assert.IsNotNull(context);
                Assert.AreEqual(ScriptType.ModSurface, context.ScriptType);
            }
        }
    }
}
