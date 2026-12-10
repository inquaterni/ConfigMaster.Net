using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class StatusPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public StatusPage Open(string path)
    {
        Navigate(path);
        WaitUntil(driver => driver.FindElements(By.Id("status-code")).Any(element => element.Displayed));
        return this;
    }

    public string Code => Text(By.Id("status-code"));

    public string Title => Text(By.Id("status-title"));

    public string Message => Text(By.Id("status-message"));
}
