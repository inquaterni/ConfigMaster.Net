using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ConfigEntryDetailsPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ConfigEntryDetailsPage Open(Guid id)
    {
        Navigate($"/ConfigEntries/Details/{id}");
        return WaitForLoaded();
    }

    public ConfigEntryDetailsPage WaitForLoaded()
    {
        WaitUntil(driver => driver.FindElements(By.Id("config-key-value")).Any(element => element.Displayed));
        return this;
    }

    public string Key => Text(By.Id("config-key-value"));

    public string Value => Text(By.Id("config-value-value"));

    public Guid Id => Guid.Parse(Text(By.Id("config-id-value")));

    public string ProjectName => Text(By.Id("config-project-value"));

    public ConfigEntryFormPage Edit()
    {
        Click(By.Id("btn-edit-config-details"));
        WaitUntil(driver => driver.FindElements(By.Id("config-form")).Any(element => element.Displayed));
        return new ConfigEntryFormPage(Driver, BaseUrl);
    }

    public ConfigEntryDeletePage Delete()
    {
        Click(By.Id("btn-delete-config-details"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-config-title")).Any(element => element.Displayed));
        return new ConfigEntryDeletePage(Driver, BaseUrl);
    }
}
