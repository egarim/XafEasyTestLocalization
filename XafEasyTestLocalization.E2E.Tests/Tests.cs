using DevExpress.CodeParser;
using DevExpress.EasyTest.Framework;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EFCore;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.Services.Localization;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using Tests.Infrastructure;
using XafEasyTestLocalization.Blazor.Server;
using XafEasyTestLocalization.Module.BusinessObjects;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

// To run functional tests for ASP.NET Web Forms and ASP.NET Core Blazor XAF Applications,
// install browser drivers: https://www.selenium.dev/documentation/getting_started/installing_browser_drivers/.
//
// -For Google Chrome: download "chromedriver.exe" from https://chromedriver.chromium.org/downloads.
// -For Microsoft Edge: download "msedgedriver.exe" from https://developer.microsoft.com/en-us/microsoft-edge/tools/webdriver/.
//
// Selenium requires a path to the downloaded driver. Add a folder with the driver to the system's PATH variable.
//
// Refer to the following article for more information: https://docs.devexpress.com/eXpressAppFramework/403852/

namespace XafEasyTestLocalization.Module.E2E.Tests;

public class XafEasyTestLocalizationTests : IDisposable {
    const string BlazorAppName = "XafEasyTestLocalizationBlazor";
    const string WinAppName = "XafEasyTestLocalizationWin";
    const string AppDBName = "XafEasyTestLocalization";
    EasyTestFixtureContext FixtureContext { get; } = new EasyTestFixtureContext();

    public XafEasyTestLocalizationTests() {
        FixtureContext.RegisterApplications(
            new BlazorApplicationOptions(BlazorAppName, string.Format(@"{0}\..\..\..\..\XafEasyTestLocalization.Blazor.Server", Environment.CurrentDirectory)),
            new WinApplicationOptions(WinAppName, string.Format(@"{0}\..\..\..\..\XafEasyTestLocalization.Win\bin\EasyTest\net8.0-windows\XafEasyTestLocalization.Win.exe", Environment.CurrentDirectory))
        );
        FixtureContext.RegisterDatabases(new DatabaseOptions(AppDBName, "XafEasyTestLocalizationEasyTest", server: @"(localdb)\mssqllocaldb"));
    }
    public void Dispose() {
        FixtureContext.CloseRunningApplications();
    }



    protected virtual IConfigurationRoot DefaultConfigurationGetConfiguration(Dictionary<string, string?> Values = null)
    {
        // Create configuration similar to TestUsingStartup
        var configData = new Dictionary<string, string?>
        {
            ["ConnectionString"] = "Data Source=SecurityValidationTest;Mode=Memory;Cache=Shared"
        };
        if (Values != null)
        {
            foreach (var kvp in Values)
            {

                configData[kvp.Key] = kvp.Value;
            }
        }
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
        return configuration;
    }
    protected virtual XafEnvironment CreateTestInstance(Startup startup)
    {


        // Initialize services with Startup configuration
        var services = new ServiceCollection();

        startup.ConfigureServices(services);

        Console.WriteLine("Startup services configured successfully");

        // Create object space provider for testing
        var objectSpaceProvider = new EFCoreObjectSpaceProvider<XafEasyTestLocalizationEFCoreDbContext>(
            (builder, _) => builder
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseLazyLoadingProxies()
                .UseChangeTrackingProxies()
        );

        // Ensure database is created and check compatibility
        var updateOs = objectSpaceProvider.CreateObjectSpace() as EFCoreObjectSpace;
        updateOs.DbContext.Database.EnsureCreated();

        // Check database schema compatibility like in ExampleTest
        Exception exception;
        var state = objectSpaceProvider.CheckDatabaseSchemaCompatibility(out exception);
        Console.WriteLine($"Database schema compatibility state: {state}");

        // Add TestingBlazorApplication to services with proper configuration for testing
        services.AddSingleton(serviceProvider =>
        {
            var app = new XafEasyTestLocalizationBlazorApplication();
            app.ServiceProvider = serviceProvider;

            // Configure for testing - disable database schema checking
            app.CheckCompatibilityType = CheckCompatibilityType.ModuleInfo;

            //var testingModule = new TestingModule();
            //app.Modules.Add(testingModule);

            app.Setup("TestApplication", objectSpaceProvider);

            return app;
        });

        // Build service provider
        var serviceProvider = services.BuildServiceProvider();
        var xafApplication = serviceProvider.GetRequiredService<XafEasyTestLocalizationBlazorApplication>();

        return new XafEnvironment
        {
            ServiceProvider = serviceProvider,
            XafApplication = xafApplication,
            ObjectSpaceProvider = objectSpaceProvider
        };
    }
    protected virtual SecurityStrategyComplex Login(string userName, string password, IObjectSpace loginObjectSpace, IObjectSpaceProvider objectSpaceProvider)
    {
        AuthenticationStandard authentication = new AuthenticationStandard();
        var security = new SecurityStrategyComplex(typeof(ApplicationUser), typeof(PermissionPolicyRole), authentication);
        security.RegisterEFCoreAdapterProviders(objectSpaceProvider);

        authentication.SetLogonParameters(new AuthenticationStandardLogonParameters(userName, password));
        security.Logon(loginObjectSpace);



        return security;
    }




    [Theory]
    [InlineData(BlazorAppName)]
    public void TestBlazorApp(string applicationName) {



        XafEnvironment components = null;
        Console.WriteLine("Testing Startup configuration with security and login functionality...");

        var configuration = DefaultConfigurationGetConfiguration();
        var startup = new Startup(configuration);
        // Create individual test instance
        components = CreateTestInstance(startup);

        Console.WriteLine("TestingBlazorApplication created and configured");
        Console.WriteLine("Application modules count: " + components.XafApplication.Modules.Count);
        //https://docs.devexpress.com/eXpressAppFramework/112595/localization/localization-basics
        components.XafApplication.CustomizeLanguage += (sender, e) =>
        {
            // Customize language settings if needed
            e.LanguageName = "es"; // Set to Spanish for this test
        };
        components.XafApplication.SetLanguage("es");
        components.XafApplication.SetFormattingCulture("es");


        // Set localization for all modules
        foreach (var module in components.XafApplication.Modules)
        {

            ModelApplicationCreatorProperties properties = ModelApplicationCreatorProperties.CreateDefault();
            ModelApplicationCreator modelApplicationCreator = ModelApplicationCreator.GetModelApplicationCreator(properties);
            ModelApplicationBase modelApplicationBase = modelApplicationCreator.CreateModelApplication();
            modelApplicationBase.AddAspect("es");
            module.DiffsStore.Load(modelApplicationBase);
            IModelApplication modelApplication = (IModelApplication)modelApplicationBase;
            modelApplicationBase.SetCurrentAspect("es");
            CaptionHelper.Setup(modelApplication);
            Console.WriteLine("Module found: " + module.GetType().Name);
        }

        //Optional just to verify the captions if needed


        //for (int i = 0; i < components.XafApplication.Model.ActionDesign.Actions.Count; i++)
        //{

        //    var ActionModel = components.XafApplication.Model.ActionDesign.Actions.GetNode(i) as IModelAction;
        //    Debug.WriteLine(ActionModel.Id);
        //    Debug.WriteLine($"Node {i}: {ActionModel.Id} - {ActionModel.Caption}- {ActionModel.GetType()}");
        //}


        FixtureContext.DropDB(AppDBName);
        var appContext = FixtureContext.CreateApplicationContext(applicationName);
        appContext.RunApplication();
        appContext.GetForm().FillForm(("User Name", "Admin"));
        appContext.GetAction("Log In").Execute();
        Assert.True(appContext.Navigate("My Details"));
        Assert.True(appContext.Navigate("Role"));
        Assert.True(appContext.Navigate("Users"));
        Assert.True(appContext.Navigate("Reports.Reports"));
    }
    [Theory]
    [InlineData(WinAppName)]
    public void TestWinApp(string applicationName) {
        FixtureContext.DropDB(AppDBName);
        var appContext = FixtureContext.CreateApplicationContext(applicationName);
        appContext.RunApplication();
        appContext.GetForm().FillForm(("User Name", "Admin"));
        appContext.GetAction("Log In").Execute();
        Assert.True(appContext.Navigate("My Details"));
        Assert.True(appContext.Navigate("Role"));
        Assert.True(appContext.Navigate("Users"));
        Assert.True(appContext.Navigate("Reports.Reports"));
    }
}
