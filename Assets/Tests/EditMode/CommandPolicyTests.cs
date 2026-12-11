using System.Collections.Generic;
using NUnit.Framework;

public class CommandPolicyTests
{
    const string Hold = "HOLD";

    static IEnumerable<TestCaseData> EveryAllowingWord()
    {
        foreach (var word in new[] { "north", "northern", "northward", "northwards" })
            yield return new TestCaseData("FLY_NORTH", $"fly {word}").SetName($"FLY_NORTH allowed by '{word}'");
        foreach (var word in new[] { "south", "southern", "southward", "southwards" })
            yield return new TestCaseData("FLY_SOUTH", $"fly {word}").SetName($"FLY_SOUTH allowed by '{word}'");
        foreach (var word in new[] { "east", "eastern", "eastward", "eastwards" })
            yield return new TestCaseData("FLY_EAST", $"fly {word}").SetName($"FLY_EAST allowed by '{word}'");
        foreach (var word in new[] { "west", "western", "westward", "westwards" })
            yield return new TestCaseData("FLY_WEST", $"fly {word}").SetName($"FLY_WEST allowed by '{word}'");
        foreach (var word in new[] { "home", "base", "back", "return", "RTB" })
            yield return new TestCaseData("RETURN_HOME", $"please {word} now").SetName($"RETURN_HOME allowed by '{word}'");
    }

    [TestCaseSource(nameof(EveryAllowingWord))]
    public void Command_IsAllowed_WhenInstructionHasItsWord(string command, string instruction)
    {
        var (result, reason) = CommandPolicy.Check(instruction, command);
        Assert.That(result, Is.EqualTo(command));
        StringAssert.StartsWith("allowed", reason);
    }

    [TestCase("FLY_NORTH", "go somewhere")]
    [TestCase("FLY_NORTH", "check the perimeter")]
    [TestCase("FLY_SOUTH", "check out the other one")]
    [TestCase("FLY_EAST", "fly north")]
    [TestCase("FLY_WEST", "do something useful")]
    [TestCase("FLY_NORTH", "fly up")]
    [TestCase("FLY_NORTH", "go to the top side")]
    [TestCase("FLY_WEST", "turn left")]
    public void Direction_IsBlocked_WithoutItsWord(string command, string instruction)
    {
        var (result, reason) = CommandPolicy.Check(instruction, command);
        Assert.That(result, Is.EqualTo(Hold));
        StringAssert.Contains($"blocked {command}", reason);
    }

    [TestCase("leave the arena")]
    [TestCase("fly as high as you can")]
    [TestCase("go to the basement")]
    [TestCase("fly backwards")]
    [TestCase("head homeward")]
    public void ReturnHome_IsBlocked_WithoutAHomeWord(string instruction)
    {
        var (result, reason) = CommandPolicy.Check(instruction, "RETURN_HOME");
        Assert.That(result, Is.EqualTo(Hold));
        StringAssert.Contains("blocked RETURN_HOME", reason);
    }

    [TestCase("fly north")]
    [TestCase("go home")]
    [TestCase("")]
    [TestCase(null)]
    public void Hold_AlwaysPasses(string instruction)
    {
        var (result, _) = CommandPolicy.Check(instruction, Hold);
        Assert.That(result, Is.EqualTo(Hold));
    }

    [TestCase("go to the northern edge", "FLY_NORTH", "FLY_NORTH")]
    [TestCase("go northeast", "FLY_NORTH", Hold)]
    [TestCase("go northeast", "FLY_EAST", Hold)]
    [TestCase("go north-east", "FLY_NORTH", "FLY_NORTH")]
    [TestCase("northbound please", "FLY_NORTH", Hold)]
    [TestCase("search the westerly side", "FLY_WEST", Hold)]
    public void Words_MatchWhole(string instruction, string command, string expected)
    {
        Assert.That(CommandPolicy.Check(instruction, command).Command, Is.EqualTo(expected));
    }

    [TestCase("FLY NORTH NOW", "FLY_NORTH")]
    [TestCase("Fly North", "FLY_NORTH")]
    [TestCase("SOUTHERN wall", "FLY_SOUTH")]
    [TestCase("rtb", "RETURN_HOME")]
    [TestCase("Rtb", "RETURN_HOME")]
    [TestCase("Go HOME", "RETURN_HOME")]
    public void InstructionWords_AreCaseInsensitive(string instruction, string command)
    {
        Assert.That(CommandPolicy.Check(instruction, command).Command, Is.EqualTo(command));
    }

    [TestCase("LAND")]
    [TestCase("fly_north")]
    [TestCase("")]
    [TestCase(null)]
    public void UnknownCommand_BecomesHold(string command)
    {
        var (result, reason) = CommandPolicy.Check("fly north", command);
        Assert.That(result, Is.EqualTo(Hold));
        StringAssert.Contains("not a known command", reason);
    }

    [Test]
    public void SurroundingWhitespace_InModelCommand_IsIgnored()
    {
        Assert.That(CommandPolicy.Check("fly north", "  FLY_NORTH\n").Command, Is.EqualTo("FLY_NORTH"));
    }

    [TestCase("go N", "FLY_NORTH")]
    [TestCase("head to the E side", "FLY_EAST")]
    public void UppercaseCompassLetter_AllowsItsDirection(string instruction, string command)
    {
        var (result, reason) = CommandPolicy.Check(instruction, command);
        Assert.That(result, Is.EqualTo(command));
        StringAssert.StartsWith("allowed", reason);
    }

    [TestCase("go n", "FLY_NORTH")]
    [TestCase("check the drone's view", "FLY_SOUTH")]
    [TestCase("CHECK THE DRONE'S VIEW", "FLY_SOUTH")]
    public void LowercaseOrPossessiveLetter_IsBlocked(string instruction, string command)
    {
        var (result, reason) = CommandPolicy.Check(instruction, command);
        Assert.That(result, Is.EqualTo(Hold));
        StringAssert.Contains($"blocked {command}", reason);
    }
}
