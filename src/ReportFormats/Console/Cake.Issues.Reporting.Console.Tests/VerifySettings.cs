namespace Cake.Issues.Reporting.Console.Tests;

using System.Runtime.CompilerServices;
using VerifyTests;

public static class VerifyConfiguration
{
    [ModuleInitializer]
    public static void Initialize() => VerifierSettings.FixNewlinesOnRead();
}
