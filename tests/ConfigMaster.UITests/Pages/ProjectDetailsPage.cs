using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ProjectDetailsPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ProjectDetailsPage Open(Guid id)
    {
        Navigate($"/Projects/Details/{id}");
        return WaitForLoaded();
    }

    public ProjectDetailsPage WaitForLoaded()
    {
        WaitUntil(driver => driver.FindElements(By.Id("project-name-value")).Any(element => element.Displayed));
        return this;
    }

    public string Name => Text(By.Id("project-name-value"));

    public string Description => Text(By.Id("project-description-value"));

    public Guid Id => Guid.Parse(Text(By.Id("project-id-value")));

    public ProjectFormPage Edit()
    {
        Click(By.Id("btn-edit-project-details"));
        WaitUntil(driver => driver.FindElements(By.Id("project-form")).Any(element => element.Displayed));
        return new ProjectFormPage(Driver, BaseUrl);
    }

    public ProjectDeletePage Delete()
    {
        Click(By.Id("btn-delete-project-details"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-project-title")).Any(element => element.Displayed));
        return new ProjectDeletePage(Driver, BaseUrl);
    }
}
