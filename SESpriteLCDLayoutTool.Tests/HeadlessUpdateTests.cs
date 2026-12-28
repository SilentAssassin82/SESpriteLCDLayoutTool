using Microsoft.VisualStudio.TestTools.UnitTesting;
using SESpriteLCDLayoutTool.Services;

namespace SESpriteLCDLayoutTool.Tests
{
    [TestClass]
    public class HeadlessUpdateTests
    {
        [TestMethod]
        public void RunHeadless_MultipleUpdate1Ticks_PreservesStateAndCapturesSpritesPerFrame()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
using VRageMath;
public sealed class BouncingSquare : MyGridProgram
{
    float _x;
    public BouncingSquare()
    {
        Runtime.UpdateFrequency = UpdateFrequency.Update1;
    }
    public void Main(string argument, UpdateType updateSource)
    {
        _x += 5f;
        var lcd = GridTerminalSystem.GetBlockWithName(""LCD Panel"") as IMyTextSurface;
        using (var frame = lcd.DrawFrame())
            frame.Add(new MySprite(SpriteType.TEXTURE, ""SquareSimple"", new Vector2(_x, 0f), new Vector2(40f, 40f), Color.White));
        Echo(_x.ToString());
    }
}";

            CodeExecutor.RunResult result = CodeExecutor.RunHeadless(script, 3);

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(3, result.SimulatedTicks);
            Assert.AreEqual(3, result.ExecutedUpdateCount);
            Assert.AreEqual(3, result.Frames.Count);
            Assert.AreEqual(3, result.SpriteCount);
            Assert.AreEqual(1, result.Frames[0].Sprites.Count);
            Assert.AreEqual(5f, result.Frames[0].Sprites[0].X);
            Assert.AreEqual(10f, result.Frames[1].Sprites[0].X);
            Assert.AreEqual(15f, result.Frames[2].Sprites[0].X);
            Assert.AreEqual("5", result.Frames[0].EchoLog[0]);
            Assert.AreEqual("10", result.Frames[1].EchoLog[0]);
            Assert.AreEqual("15", result.Frames[2].EchoLog[0]);
            StringAssert.Contains(result.ToJson(), "\"simulatedTicks\":3");
            StringAssert.Contains(result.ToJson(), "\"x\":5");
        }

        [TestMethod]
        public void RunHeadless_Update10_RunsOnlyOnTenTickBoundaries()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
public sealed class PeriodicProgram : MyGridProgram
{
    public PeriodicProgram()
    {
        Runtime.UpdateFrequency = UpdateFrequency.Update10;
    }
    public void Main(string argument, UpdateType updateSource)
    {
        Echo(((int)updateSource).ToString());
    }
}";

            CodeExecutor.RunResult result = CodeExecutor.RunHeadless(script, 25);

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(25, result.SimulatedTicks);
            Assert.AreEqual(2, result.ExecutedUpdateCount);
            Assert.AreEqual(10, result.Frames[0].Tick);
            Assert.AreEqual(20, result.Frames[1].Tick);
            Assert.AreEqual(32, result.Frames[0].UpdateType);
            Assert.AreEqual("32", result.Frames[0].EchoLog[0]);
        }

        [TestMethod]
        public void RunHeadless_Update100_RunsOnHundredTickBoundaries()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
public sealed class SlowProgram : MyGridProgram
{
    public SlowProgram()
    {
        Runtime.UpdateFrequency = UpdateFrequency.Update100;
    }
    public void Main(string argument, UpdateType updateSource)
    {
        Echo(((int)updateSource).ToString());
    }
}";

            CodeExecutor.RunResult result = CodeExecutor.RunHeadless(script, 205);

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(2, result.ExecutedUpdateCount);
            Assert.AreEqual(100, result.Frames[0].Tick);
            Assert.AreEqual(200, result.Frames[1].Tick);
            Assert.AreEqual(64, result.Frames[0].UpdateType);
        }

        [TestMethod]
        public void RunHeadless_OnceIsConsumedButUpdate1Continues()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
public sealed class OnceProgram : MyGridProgram
{
    public OnceProgram()
    {
        Runtime.UpdateFrequency = UpdateFrequency.Update1 | UpdateFrequency.Once;
    }
    public void Main(string argument, UpdateType updateSource)
    {
        Echo(((int)updateSource).ToString());
    }
}";

            CodeExecutor.RunResult result = CodeExecutor.RunHeadless(script, 3);

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(3, result.ExecutedUpdateCount);
            Assert.AreEqual(144, result.Frames[0].UpdateType);
            Assert.AreEqual(16, result.Frames[1].UpdateType);
            Assert.AreEqual(16, result.Frames[2].UpdateType);
        }

        [TestMethod]
        public void RunHeadless_OnceCanBeRearmedFromMain()
        {
            const string script = @"
using Sandbox.ModAPI.Ingame;
public sealed class RearmOnceProgram : MyGridProgram
{
    int _calls;
    public RearmOnceProgram()
    {
        Runtime.UpdateFrequency = UpdateFrequency.Once;
    }
    public void Main(string argument, UpdateType updateSource)
    {
        _calls++;
        Echo(_calls.ToString());
        if (_calls == 1)
            Runtime.UpdateFrequency = UpdateFrequency.Once;
    }
}";

            CodeExecutor.RunResult result = CodeExecutor.RunHeadless(script, 3);

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(2, result.ExecutedUpdateCount);
            Assert.AreEqual(1, result.Frames[0].Tick);
            Assert.AreEqual(2, result.Frames[1].Tick);
            Assert.AreEqual("1", result.Frames[0].EchoLog[0]);
            Assert.AreEqual("2", result.Frames[1].EchoLog[0]);
        }
    }
}
