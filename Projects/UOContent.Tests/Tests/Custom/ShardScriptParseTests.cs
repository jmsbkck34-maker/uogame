using System.Collections.Generic;
using Server.Custom.Assist;
using Xunit;

namespace UOContent.Tests.Custom;

public class ShardScriptParseTests
{
    private static ScriptProgram Parse(params string[] lines) => ShardScripts.Parse(new List<string>(lines));

    [Fact]
    public void ExamplesParseClean()
    {
        foreach (var ex in ScriptExamples.All)
        {
            var p = ShardScripts.Parse(new List<string>(ex.Lines));
            Assert.True(p.Errors.Count == 0, $"{ex.Name}: {string.Join("; ", p.Errors)}");
        }
    }

    [Fact]
    public void IfChainJumps()
    {
        // 0 if, 1 msg, 2 elseif, 3 msg, 4 else, 5 msg, 6 endif, 7 msg
        var p = Parse("if poisoned", "msg a", "elseif hits% < 50", "msg b", "else", "msg c", "endif", "msg d");
        Assert.Empty(p.Errors);
        Assert.Equal(2, p.Next[0]); // if false -> elseif
        Assert.Equal(4, p.Next[2]); // elseif false -> else
        Assert.Equal(6, p.End[2]);  // falling into elseif -> endif
        Assert.Equal(6, p.End[4]);  // falling into else -> endif
    }

    [Fact]
    public void LoopJumpsAndBreak()
    {
        // 0 while, 1 for, 2 break, 3 endfor, 4 wait, 5 endwhile
        var p = Parse("while not dead", "for 3", "break", "endfor", "wait 100", "endwhile");
        Assert.Empty(p.Errors);
        Assert.Equal(6, p.LoopExit[0]);
        Assert.Equal(0, p.LoopHead[5]);
        Assert.Equal(4, p.LoopExit[1]);
        Assert.Equal(1, p.LoopHead[3]);
        Assert.Equal(1, p.BreakLoop[2]); // break leaves the innermost loop (the for)
    }

    [Theory]
    [InlineData("jump around")]                 // unknown command
    [InlineData("if poisoned", "msg x")]          // never closed
    [InlineData("endwhile")]                      // close without open
    [InlineData("break")]                         // break outside a loop
    [InlineData("if sleepy", "endif")]            // unknown condition
    [InlineData("wait soon")]                     // wait needs a number
    [InlineData("for many", "endfor")]            // for needs a number
    public void ReportsProblems(params string[] lines) => Assert.NotEmpty(Parse(lines).Errors);

    [Fact]
    public void NotesAndBlankLinesIgnored()
    {
        var p = Parse("// note", "", "# also a note", "msg hi");
        Assert.Empty(p.Errors);
        Assert.Single(p.Lines);
    }
    [Fact]
    public void ConvertsRazorEnhancedPython()
    {
        var py = new[]
        {
            "import sys",
            "# heal loop",
            "while True:",
            "    if Player.Hits < 50:",
            "        Spells.CastMagery('Greater Heal')",
            "        Target.WaitForTarget(3000, False)",
            "        Target.Self()",
            "    elif Player.Poisoned:",
            "        Spells.CastMagery(\"Cure\")",
            "    else:",
            "        Player.UseSkill('Meditation')",
            "    for i in range(3):",
            "        Misc.Pause(500)",
            "    Player.Fly()",
        };
        var lines = ScriptImport.Convert(py, out var skipped);
        Assert.Equal(1, skipped);
        var p = ShardScripts.Parse(lines);
        Assert.True(p.Errors.Count == 0, string.Join("; ", p.Errors) + " | " + string.Join(" | ", lines));
        Assert.Contains(lines, l => l.Trim() == "cast Greater Heal");
        Assert.Contains(lines, l => l.Trim() == "endwhile");
    }
}
