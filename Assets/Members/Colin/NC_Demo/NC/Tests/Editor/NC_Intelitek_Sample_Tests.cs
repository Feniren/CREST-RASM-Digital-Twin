using System.Linq;
using NUnit.Framework;

// Intelitek's own sample programs, installed with CNCBase (Documents\Intelitek\CNCBase for Intelitek
// CNC & Fanuc emulator\ProMill|ProTurn\Samples). Unlike the shipped demo programs, nobody on this
// project wrote them, so they test the dialect assumptions instead of agreeing with them.
public class NC_Intelitek_Sample_Tests
{
    // ProMill\Samples\SUPERMAN_MET.NC, verbatim. Every arc fits only as an absolute centre.
    const string Superman_Met =
@"; WORKPIECE IS 75 X 50 X 35 MM MACHINABLE WAX WORKPIECE
; INITIALIZE STOCK TO X=0 Y=0 Z=0
; TOOL 01 IS 3 MM END MILL
G00 Z2.5;
G90 X0 Y0;
M03 S1500;
X12 Y38;
G01 Z-0.5 F200;
G02 X44 Y38 I28 J18
G02 X28 Y5 I4 J37
G02 X12 Y38 I52 J37
G00 Z2.5;
X34 Y32
G01 Z-0.5;
G03 X28 Y26 I28 J32
G02 X22 Y20 I28 J20
G00 Z2.5;
M05;
X0 Y0;
M02;
";

    // ProTurn\Samples\PAWN_MET.NC, opening blocks (banner comment lines dropped, M02 added): a 19 mm bar,
    // G00 X10 is clear and X9.50 the surface, so X is a radius.
    const string Pawn_Met_Head =
@"; PAWN SAMPLE PROGRAM
; WORKPIECE IS A 75MM x 19MM DELRIN WORKPIECE
; TOOL 01 IS A PROFILING TOOL
; THIS PROGRAM FOR TURNING CENTERS
G90; ABSOLUTE PROGRAMMING MODE ACTIVE
G00 X10 Z51; TOOL AWAY FROM WORKPIECE
M06 T01; SELECT TOOL 01 FOR USE
M03 S1500; SPINDLE ON
X10.00; TOOL TOWARD WORKPIECE
Z24.00; TOOL TO START
G01 X9.50 F175; PLUNGE TOOL
Z22.25
M02
";

    static int Count(NC_Plan plan, NC_Notice.Level level, string text) =>
        plan.Notices.Count(n => n.Severity == level && n.Message.Contains(text));

    [Test]
    public void Superman_Sample_Arcs_Alarm_And_Name_Absolute_Centres()
    {
        var plan = NC_Planner.Plan(NC_Parser.Parse("SUPERMAN_MET.NC", Superman_Met));
        Assert.That(plan.Has_Alarm, Is.True, "incremental I/J cannot honour these arcs");
        Assert.That(Count(plan, NC_Notice.Level.Alarm, "arc radius mismatch"), Is.EqualTo(5));
        Assert.That(Count(plan, NC_Notice.Level.Warning, "absolute arc centre"), Is.EqualTo(5), string.Join("; ", plan.Notices));
    }

    [Test]
    public void Arc_That_Fits_Neither_Reading_Gets_No_Absolute_Hint()
    {
        var plan = NC_Planner.Plan(NC_Parser.Parse("t", "M03\nG01 X10 Y0 F100\nG02 X0 Y10 I1 J2"));
        Assert.That(Count(plan, NC_Notice.Level.Alarm, "arc radius mismatch"), Is.EqualTo(1));
        Assert.That(Count(plan, NC_Notice.Level.Warning, "absolute arc centre"), Is.Zero);
    }

    [Test]
    public void Pawn_Sample_Is_Flagged_As_Radius_Dialect()
    {
        var plan = NC_Lathe_Planner.Plan(NC_Parser.Parse("PAWN_MET.NC", Pawn_Met_Head));
        var hint = plan.Notices.Where(n => n.Severity == NC_Notice.Level.Warning && n.Message.Contains("X a radius")).ToList();
        Assert.That(hint.Count, Is.EqualTo(1), string.Join("; ", plan.Notices));
        Assert.That(hint[0].Line, Is.EqualTo(5));
    }

    [Test]
    public void Fanuc_G90_Cycle_Is_Not_Mistaken_For_The_Radius_Dialect()
    {
        var plan = NC_Lathe_Planner.Plan(NC_Parser.Parse("t", "G00 X30 Z2\nG90 X26 Z-20 F0.2"));
        Assert.That(Count(plan, NC_Notice.Level.Warning, "single-pass cycles"), Is.EqualTo(1));
        Assert.That(Count(plan, NC_Notice.Level.Warning, "X a radius"), Is.Zero);
    }
}
