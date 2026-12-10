using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ProjectFormPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ProjectFormPage OpenCreate()
    {
        Navigate("/Projects/Create");
        WaitForForm();
        return this;
    }

    public ProjectFormPage OpenEdit(Guid id)
    {
        Navigate($"/Projects/Edit/{id}");
        WaitForForm();
        return this;
    }

    public ProjectFormPage Fill(string name, string description)
    {
        Type(By.Id("project-name"), name);
        Type(By.Id("project-description"), description);
        return this;
    }

    public void Save() => Click(By.Id("btn-save-project"));

    public string Title => Text(By.Id("project-form-title"));

    public string ValidationSummary => Text(By.Id("validation-summary"));

    public ProjectFormPage WaitForNameError(string message)
    {
        WaitForText(By.Id("project-name-error"), message);
        return this;
    }

    public ProjectFormPage WaitForValidationSummary(string message)
    {
        WaitForText(By.Id("validation-summary"), message);
        return this;
    }

    private void WaitForForm() =>
        WaitUntil(driver => driver.FindElements(By.Id("project-form")).Any(element => element.Displayed));
}
