using System.Runtime.CompilerServices;

// The EditMode test assembly drives the internal content-load seams (T141): the catalog-factory overload of
// RunCatalogBuilder.Build and the GameplayContentLoadResult factories.
[assembly: InternalsVisibleTo("IdleFactory.EditModeTests")]
// The PlayMode test assembly reads the look views the bootstrap composes (T650: CoreGameFoundationBootstrap.LookViews).
[assembly: InternalsVisibleTo("IdleFactory.PlayModeTests")]
