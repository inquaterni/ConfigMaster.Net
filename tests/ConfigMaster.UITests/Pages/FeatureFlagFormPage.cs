using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class FeatureFlagFormPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public FeatureFlagFormPage OpenCreate(Guid? projectId = null)
    {
        Navigate(projectId is null
            ? "/FeatureFlags/Create"
            : $"/FeatureFlags/Create?projectId={projectId}");
        WaitForForm();
        return this;
    }

    public FeatureFlagFormPage OpenEdit(Guid id)
    {
        Navigate($"/FeatureFlags/Edit/{id}");
        WaitForForm();
        return this;
    }

    public FeatureFlagFormPage SelectProject(Guid projectId)
    {
        SelectByValue(By.Id("flag-project"), projectId.ToString());
        return this;
    }

    public string ProjectName => Element(By.Id("flag-project")).GetAttribute("value") ?? string.Empty;

    public FeatureFlagFormPage Fill(string key, string description)
    {
        Type(By.Id("flag-key"), key);
        Type(By.Id("flag-description"), description);
        return this;
    }

    public FeatureFlagFormPage SetEnabled(bool enabled)
    {
        var checkbox = Element(By.Id("flag-enabled"));
        if (checkbox.Selected != enabled)
        {
            checkbox.Click();
        }

        return this;
    }

    public void Save() => Click(By.Id("btn-save-flag"));

    public string ValidationSummary => Text(By.Id("validation-summary"));

    public FeatureFlagFormPage WaitForKeyError(string message)
    {
        WaitForText(By.Id("flag-key-error"), message);
        return this;
    }

    public FeatureFlagFormPage WaitForValidationSummary(string message)
    {
        WaitForText(By.Id("validation-summary"), message);
        return this;
    }

    private void WaitForForm() =>
        WaitUntil(driver => driver.FindElements(By.Id("flag-form")).Any(element => element.Displayed));
}
