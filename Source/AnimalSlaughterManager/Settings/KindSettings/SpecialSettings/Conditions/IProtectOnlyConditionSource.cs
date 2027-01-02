namespace ASM;

/// <summary>
/// Marks a condition source whose entries go to the protection list alone: the rows' source asks such a source for the
/// add menu of the protection list and for the replace menu of a protection rule's row, and leaves it out for the
/// force-cull list. A marker of its own, not a member of IConditionOptionsSource: that contract is shared with the
/// integrations, and its signature stays as it is.
/// </summary>
public interface IProtectOnlyConditionSource
{
}
