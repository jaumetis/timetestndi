namespace TimeTestNDI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        Ndi.PatternSender.ShutdownNdi();
    }
}
