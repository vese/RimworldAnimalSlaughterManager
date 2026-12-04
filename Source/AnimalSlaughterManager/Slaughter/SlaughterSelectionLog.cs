using System.Text;
using Verse;

namespace ASM;

/// <summary>
/// The breakdown of one build of the slaughter list (SlaughterListBuilder), written to the log as one message
/// under verbose logging. With the logging off the build talks to <see cref="None"/>, which collects nothing.
/// </summary>
public sealed class SlaughterSelectionLog
{
    /// <summary>The log of verbose logging switched off: nothing is collected and nothing is written.</summary>
    public static readonly SlaughterSelectionLog None = new() { enabled = false };

    private readonly StringBuilder lines = new();
    private bool enabled = true;

    /// <summary>Adds a line of the breakdown, each <paramref name="indent"/> stepping two spaces in.</summary>
    public void AddLine(string line, int indent = 1)
    {
        if (enabled)
        {
            lines.Append(' ', indent * 2).Append(line).Append('\n');
        }
    }

    /// <summary>Writes the collected breakdown to the log under the summary line.</summary>
    public void Write(string summary)
    {
        if (enabled)
        {
            Log.Message("[ASM] Slaughter list: " + summary + "\n" + lines.ToString().TrimEnd());
        }
    }
}
