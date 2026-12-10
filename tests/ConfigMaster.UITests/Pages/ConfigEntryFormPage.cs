using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ConfigEntryFormPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ConfigEntryFormPage OpenCreate(Guid? projectId = null)
    {
        Navigate(projectId is null
            ? "/ConfigEntries/Create"
            : $"/ConfigEntries/Create?projectId={projectId}");
        WaitForForm();
        return this;
    }

    public ConfigEntryFormPage OpenEdit(Guid id)
    {
        Navigate($"/ConfigEntries/Edit/{id}");
        WaitForForm();
        return this;
    }

    public ConfigEntryFormPage SelectProject(Guid projectId)
    {
        SelectByValue(By.Id("config-project"), projectId.ToString());
        return this;
    }

    public string ProjectName => Element(By.Id("config-project")).GetAttribute("value") ?? string.Empty;

    public ConfigEntryFormPage Fill(string key, string value)
    {
        Type(By.Id("config-key"), key);
        Type(By.Id("config-value"), value);
        return this;
    }

    public void Save() => Click(By.Id("btn-save-config"));

    public string ValidationSummary => Text(By.Id("validation-summary"));

    public ConfigEntryFormPage WaitForKeyError(string message)
    {
        WaitForText(By.Id("config-key-error"), message);
        return this;
    }

    public ConfigEntryFormPage WaitForValueError(string message)
    {
        WaitForText(By.Id("config-value-error"), message);
        return this;
    }

    public ConfigEntryFormPage WaitForValidationSummary(string message)
    {
        WaitForText(By.Id("validation-summary"), message);
        return this;
    }

    private void WaitForForm() =>
        WaitUntil(driver => driver.FindElements(By.Id("config-form")).Any(element => element.Displayed));
}
