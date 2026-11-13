
namespace TheEditorWasReplaced.Sidebar;

internal static class GameInputPatches
{
  public static bool OpenPrefix()
  {
    if (SidebarSearch.ConsumeSearchReveal())
    {
      SidebarSearch.SetSearchVisible(false);
      return false;
    }
    if (!SidebarSearch.HasSearchText)
      return true;
    SidebarSearch.ClearSearch();
    return false;
  }
}
