using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class FeatureFlagDeletePage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public FeatureFlagDeletePage Open(Guid id)
    {
        Navigate($"/FeatureFlags/Delete/{id}");
        WaitUntil(driver =>
            driver.FindElements(By.Id("delete-flag-title")).Any(element => element.Displayed)
            || driver.FindElements(By.Id("status-code")).Any(element => element.Displayed));
        return this;
    }

    public bool IsNotFound => IsVisible(By.Id("status-code"));

    public string Key => Text(By.Id("delete-flag-key"));

    public void Confirm()
    {
        Click(By.Id("btn-confirm-delete-flag"));
        WaitUntil(driver => driver.FindElements(By.Id("flags-title")).Any(element => element.Displayed));
    }
}
