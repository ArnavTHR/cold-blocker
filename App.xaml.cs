using System;
using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;
using ColdBlocker.Services;

namespace ColdBlocker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            DatabaseService.Initialize();
        }
        catch (Exception ex) when (
            ex is SqliteException ||
            ex is IOException ||
            ex is UnauthorizedAccessException)
        {
            MessageBox.Show(
                "Unable to initialize database.\n\n" + ex.Message,
                "ColdBlocker Database Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            Shutdown();
            return;
        }

        base.OnStartup(e);
    }
    protected override void OnExit(ExitEventArgs e)
{
    try
    {
        BlockingService.StopBlocking();
    }
    catch (Exception ex) when (
        ex is IOException ||
        ex is UnauthorizedAccessException)
    {
        System.Diagnostics.Debug.WriteLine(
            ex.Message
        );
    }

    base.OnExit(e);
}
}