// Only compiled by tools/core-tests/CoreTests.csproj, never by Unity.
// Unity runs Edit Mode tests with the project root as the working directory, and
// some tests read repository files by relative path. dotnet test starts in bin/,
// so this assembly-wide setup moves to the repository root first.
using System;
using System.IO;
using NUnit.Framework;

[SetUpFixture]
public sealed class RepositoryRootSetUp
{
    [OneTimeSetUp]
    public void UseRepositoryRootAsWorkingDirectory()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "ProjectSettings")))
        {
            directory = directory.Parent;
        }

        if (directory == null)
        {
            throw new InvalidOperationException("Repository root (folder with ProjectSettings/) not found above " + TestContext.CurrentContext.TestDirectory);
        }

        Environment.CurrentDirectory = directory.FullName;
    }
}
