namespace XaiverDraw.Core;

/// <summary>In-place settings navigation. Return page is the last actually displayed workspace tab.</summary>
public sealed class WorkspaceNavigation
{
    public const int Home=0;
    public const int LastWorkspace=5;
    public int CurrentPage { get; private set; } = Home;
    public bool SettingsOpen { get; private set; }
    public void VisitWorkspace(int page)
    {
        if(!SettingsOpen && page is >=Home and <=LastWorkspace)CurrentPage=page;
    }
    public void OpenSettings()=>SettingsOpen=true;
    public int Back(){SettingsOpen=false;return CurrentPage;}
    public int GoHome(){SettingsOpen=false;CurrentPage=Home;return Home;}
}
