namespace ASM;

/// <summary>Supplies a dropdown with data: the selectable values, the current one, how to label
/// them and how to apply a choice. The dropdown itself decides how to render them.</summary>
public interface IDropdownController
{
    /// <summary>Width the dropdown occupies in its row.</summary>
    float Width { get; }

    /// <summary>Renders through the shared <see cref="Dropdown"/> widget.</summary>
    void Draw(float x, float y);
}
