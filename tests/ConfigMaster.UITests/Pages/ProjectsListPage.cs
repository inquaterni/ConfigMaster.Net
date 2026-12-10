using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ProjectsListPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ProjectsListPage Open()
    {
        Navigate("/Projects");
        WaitUntil(driver => driver.FindElements(By.Id("projects-title")).Any(element => element.Displayed));
        return this;
    }

    public ProjectsListPage Search(string query)
    {
        Type(By.Id("projects-search-input"), query);
        Click(By.Id("btn-search-projects"));
        WaitForUrlPart("q=");
        WaitUntil(driver => driver.FindElements(By.Id("projects-search-input")).Any(element => element.Displayed));
        return this;
    }

    public bool HasProject(string name) =>
        Driver.FindElements(RowLink("projects-table", name, "btn-details-project-")).Count > 0;

    public bool IsEmptyStateVisible => IsVisible(By.Id("projects-empty"));

    public ProjectFormPage Create()
    {
        Click(By.Id("btn-create-project"));
        WaitUntil(driver => driver.FindElements(By.Id("project-form")).Any(element => element.Displayed));
        return new ProjectFormPage(Driver, BaseUrl);
    }

    public ProjectFormPage Edit(string name)
    {
        Click(RowAction("projects-table", name, "btn-edit-project-"));
        WaitUntil(driver => driver.FindElements(By.Id("project-form")).Any(element => element.Displayed));
        return new ProjectFormPage(Driver, BaseUrl);
    }

    public ProjectDeletePage Delete(string name)
    {
        Click(RowAction("projects-table", name, "btn-delete-project-"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-project-title")).Any(element => element.Displayed));
        return new ProjectDeletePage(Driver, BaseUrl);
    }
}
