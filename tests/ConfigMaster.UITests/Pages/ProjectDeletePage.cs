using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ProjectDeletePage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ProjectDeletePage Open(Guid id)
    {
        Navigate($"/Projects/Delete/{id}");
        WaitUntil(driver =>
            driver.FindElements(By.Id("delete-project-title")).Any(element => element.Displayed)
            || driver.FindElements(By.Id("status-code")).Any(element => element.Displayed));
        return this;
    }

    public bool IsNotFound => IsVisible(By.Id("status-code"));

    public string Name => Text(By.Id("delete-project-name"));

    public void Confirm()
    {
        Click(By.Id("btn-confirm-delete-project"));
        WaitUntil(driver => driver.FindElements(By.Id("projects-title")).Any(element => element.Displayed));
    }
}
