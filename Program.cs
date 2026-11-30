namespace BLogicDevTool;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static int Main(string[] args)
    {
        // Hidden staging license proxy started by the Payment Gateway switch; it never shows UI.
        if (args.Length > 0 && args[0] == LicenseProxy.Argument)
            return LicenseProxy.Run(args);

        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
        return 0;
    }
}