namespace XaiverDraw.Core;

/// <summary>Seven native workspace tabs; settings is a peer tab, never a distinct window or mode.</summary>
public sealed class WorkspaceNavigation
{
    public const int Home=0;
    public const int Settings=6;
    public const int LastWorkspace=Settings;
    public int CurrentPage { get; private set; } = Home;
    public void VisitWorkspace(int page)
    {
        if(page is >=Home and <=LastWorkspace)CurrentPage=page;
    }
}
