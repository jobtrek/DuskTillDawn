using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace DuskTillDawn.Core.Tests;

internal static class TestSetup
{
    [ModuleInitializer]
    internal static void LoadIncidentData()
    {
        foreach (string file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "data", "incidents"), "*.json"))
        {
            IncidentCatalog.Load(File.ReadAllText(file));
        }
    }
}
