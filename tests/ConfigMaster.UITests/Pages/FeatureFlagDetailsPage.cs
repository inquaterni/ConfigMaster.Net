using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class FeatureFlagDetailsPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public FeatureFlagDetailsPage Open(Guid id)
    {
        Navigate($"/FeatureFlags/Details/{id}");
        return WaitForLoaded();
    }

    public FeatureFlagDetailsPage WaitForLoaded()
    {
        WaitUntil(driver => driver.FindElements(By.Id("flag-key-value")).Any(element => element.Displayed));
        return this;
    }

    public string Key => Text(By.Id("flag-key-value"));

    public string Status => Text(By.Id("flag-enabled-value"));

    public string Description => Text(By.Id("flag-description-value"));

    public Guid Id => Guid.Parse(Text(By.Id("flag-id-value")));

    public string ProjectName => Text(By.Id("flag-project-value"));

    public FeatureFlagFormPage Edit()
    {
        Click(By.Id("btn-edit-flag-details"));
        WaitUntil(driver => driver.FindElements(By.Id("flag-form")).Any(element => element.Displayed));
        return new FeatureFlagFormPage(Driver, BaseUrl);
    }

    public FeatureFlagDeletePage Delete()
    {
        Click(By.Id("btn-delete-flag-details"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-flag-title")).Any(element => element.Displayed));
        return new FeatureFlagDeletePage(Driver, BaseUrl);
    }
}
