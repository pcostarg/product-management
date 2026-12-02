using ProductManagement.IntegrationTests.Infrastructure;
using Reqnroll;
using Reqnroll.BoDi;

namespace ProductManagement.IntegrationTests.Bdd.Hooks;

[Binding]
public sealed class BddTestHooks
{
    private static IntegrationTestWebAppFactory? _factory;

    [BeforeTestRun]
    public static async Task StartTestHostAsync()
    {
        _factory = new IntegrationTestWebAppFactory();
        await _factory.InitializeAsync();
    }

    [AfterTestRun]
    public static async Task StopTestHostAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
            _factory = null;
        }
    }

    [BeforeScenario]
    public void RegisterHttpClient(IObjectContainer objectContainer)
    {
        IntegrationTestWebAppFactory factory = _factory
            ?? throw new InvalidOperationException("BDD test host has not been initialized.");

        objectContainer.RegisterInstanceAs(factory.CreateClient());
    }
}
