// Disable parallelism between test classes that share WebApplicationFactory<Program>
// to prevent race conditions on ASP.NET Core static host initialization.
[assembly: Xunit.CollectionBehavior(Xunit.CollectionBehavior.CollectionPerAssembly, DisableTestParallelization = true)]
