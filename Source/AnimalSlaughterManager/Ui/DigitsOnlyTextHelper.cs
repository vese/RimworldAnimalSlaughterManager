using System.Text;

namespace ASM;

/// <summary>
/// The text of a field that takes digits only — the limit columns of the slaughter manager's table: of what the field
/// returned only the ten ASCII digits stay (<see cref="GetDigitsOnly"/>). What is not a digit is dropped rather than
/// refused, so a pasted «12 abc 3» leaves «123»: letters, signs and spaces never enter the field, from the keyboard or
/// pasted. The digits are then shown as the number they name (<see cref="GetWithoutLeadingZeros"/>), as the game's
/// numeric field shows it.
/// </summary>
public static class DigitsOnlyTextHelper
{
    /// <summary>
    /// <paramref name="text"/> without every character but '0'…'9'. Null and a text without digits give an empty
    /// string; a text of digits only is returned as it is.
    /// </summary>
    public static string GetDigitsOnly(string? text)
    {
        // Not string.IsNullOrEmpty: the reference assemblies of 1.6 do not tell that the text is not null after it.
        if (text == null || text.Length == 0)
        {
            return string.Empty;
        }

        int firstOther = -1;

        for (int i = 0; i < text.Length; i++)
        {
            // Not char.IsDigit: it lets through the digits of other scripts, which int.TryParse does not take.
            if (text[i] < '0' || text[i] > '9')
            {
                firstOther = i;
                break;
            }
        }

        if (firstOther < 0)
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        sb.Append(text, 0, firstOther);

        for (int i = firstOther + 1; i < text.Length; i++)
        {
            char c = text[i];

            if (c >= '0' && c <= '9')
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// <paramref name="text"/> of digits without the zeros in front of its other digits — what the game's numeric
    /// field shows for what was typed: «05» and «007» give «5» and «7», a text of zeros gives «0». An empty text, «0»
    /// and a text that does not start with a zero are returned as they are.
    /// </summary>
    public static string GetWithoutLeadingZeros(string text)
    {
        int zeros = 0;

        // The last zero stays: «0» alone is a number too.
        while (zeros < text.Length - 1 && text[zeros] == '0')
        {
            zeros++;
        }

        return zeros == 0 ? text : text.Substring(zeros);
    }
}
