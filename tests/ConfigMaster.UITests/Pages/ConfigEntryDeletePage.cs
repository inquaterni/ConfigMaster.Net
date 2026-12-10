using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ConfigEntryDeletePage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ConfigEntryDeletePage Open(Guid id)
    {
        Navigate($"/ConfigEntries/Delete/{id}");
        WaitUntil(driver =>
            driver.FindElements(By.Id("delete-config-title")).Any(element => element.Displayed)
            || driver.FindElements(By.Id("status-code")).Any(element => element.Displayed));
        return this;
    }

    public bool IsNotFound => IsVisible(By.Id("status-code"));

    public string Key => Text(By.Id("delete-config-key"));

    public void Confirm()
    {
        Click(By.Id("btn-confirm-delete-config"));
        WaitUntil(driver => driver.FindElements(By.Id("configs-title")).Any(element => element.Displayed));
    }
}
