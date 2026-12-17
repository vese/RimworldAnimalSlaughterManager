using System.Text;
using Verse;

namespace ASM;

/// <summary>
/// The breakdown of one build of the slaughter list (SlaughterListBuilder), written to the log as one message
/// under verbose logging. Created with the verbose-logging setting: switched off, it collects nothing and writes nothing.
/// </summary>
public sealed class SlaughterSelectionLog
{
    private readonly StringBuilder lines = new();
    private readonly bool enabled;
    private readonly Map? map;

    /// <summary>
    /// Collects the breakdown only when verbose logging is on. <paramref name="map"/> is the map the list is built
    /// for: its name opens the line (LogHelper).
    /// </summary>
    public SlaughterSelectionLog(bool enabled, Map? map = null)
    {
        this.enabled = enabled;
        this.map = map;
    }

    /// <summary>Whether the breakdown is collected: with it off the build skips the work only the log needs.</summary>
    public bool Enabled => enabled;

    /// <summary>Adds a line of the breakdown, each <paramref name="indent"/> stepping two spaces in.</summary>
    public void AddLine(string line, int indent = 1)
    {
        if (enabled)
        {
            lines.Append(' ', indent * 2).Append(line).Append('\n');
        }
    }

    /// <summary>Writes the collected breakdown to the log under the summary line, the map named first.</summary>
    public void Write(string summary)
    {
        if (enabled)
        {
            LogHelper.Message(map, "Slaughter list: " + summary + "\n" + lines.ToString().TrimEnd());
        }
    }
}
