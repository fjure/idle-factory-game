using System.Runtime.CompilerServices;

// T632: the dev-only overdraw proxy (IdleFactory.DevToolsTests) reuses the PlayMode fixture helpers (RunPlayerFixtures, RunSceneRun).
[assembly: InternalsVisibleTo("IdleFactory.DevToolsTests")]
