using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;

namespace ConfigMaster.UITests.Configuration;

public static class BrowserFactory
{
    public static IWebDriver Create()
    {
        var settings = BrowserConfig.Current;

        return settings.Browser switch
        {
            "zen" or "firefox" => CreateFirefox(settings),
            "chrome" => CreateChrome(settings),
            _ => throw new InvalidOperationException(
                $"Unsupported browser '{settings.Browser}'. Use zen, firefox or chrome.")
        };
    }

    private static FirefoxDriver CreateFirefox(BrowserSettings settings)
    {
        var options = new FirefoxOptions();

        if (!string.IsNullOrWhiteSpace(settings.BrowserPath))
        {
            options.BinaryLocation = settings.BrowserPath;
        }

        options.AddArgument("-headless");
        options.SetPreference("browser.shell.checkDefaultBrowser", false);
        options.SetPreference("browser.startup.homepage_override.mstone", "ignore");
        options.SetPreference("datareporting.policy.dataSubmissionEnabled", false);
        options.SetPreference("toolkit.telemetry.reportingpolicy.firstRun", false);
        options.SetPreference("geo.enabled", false);

        var service = CreateFirefoxService(settings.DriverPath);
        return new FirefoxDriver(service, options, TimeSpan.FromSeconds(60));
    }

    private static FirefoxDriverService CreateFirefoxService(string driverPath)
    {
        if (string.IsNullOrWhiteSpace(driverPath))
        {
            return FirefoxDriverService.CreateDefaultService();
        }

        if (Directory.Exists(driverPath))
        {
            return FirefoxDriverService.CreateDefaultService(driverPath);
        }

        var directory = Path.GetDirectoryName(driverPath);
        var executable = Path.GetFileName(driverPath);

        return FirefoxDriverService.CreateDefaultService(
            string.IsNullOrWhiteSpace(directory) ? "." : directory,
            executable);
    }

    private static ChromeDriver CreateChrome(BrowserSettings settings)
    {
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");

        if (!string.IsNullOrWhiteSpace(settings.BrowserPath))
        {
            options.BinaryLocation = settings.BrowserPath;
        }

        return new ChromeDriver(options);
    }
}
