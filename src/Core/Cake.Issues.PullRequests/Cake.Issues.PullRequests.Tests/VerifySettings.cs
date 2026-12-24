namespace Cake.Issues.PullRequests.Tests;

using System.Runtime.CompilerServices;
using VerifyTests;

public static class VerifyConfiguration
{
    [ModuleInitializer]
    public static void Initialize() => VerifierSettings.FixNewlinesOnRead();
}
