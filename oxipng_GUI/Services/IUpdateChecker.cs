namespace OxipngGui.Services;

public interface IUpdateChecker
{
    Task<Version?> FindNewerVersionAsync();
}
