using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class FeatureFlagsListPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public FeatureFlagsListPage Open()
    {
        Navigate("/FeatureFlags");
        WaitUntil(driver => driver.FindElements(By.Id("flags-title")).Any(element => element.Displayed));
        return this;
    }

    public FeatureFlagsListPage Search(string query)
    {
        Type(By.Id("flags-search-input"), query);
        Click(By.Id("btn-filter-flags"));
        WaitForUrlPart("q=");
        return this;
    }

    public FeatureFlagsListPage FilterByProject(Guid projectId)
    {
        SelectByValue(By.Id("flags-project-filter"), projectId.ToString());
        Click(By.Id("btn-filter-flags"));
        WaitForUrlPart("projectId=");
        return this;
    }

    public bool HasFlag(string key) =>
        Driver.FindElements(RowLink("flags-table", key, "btn-details-flag-")).Count > 0;

    public string StatusOf(Guid id) => Text(By.Id($"flag-status-{id}"));

    public FeatureFlagsListPage WaitForStatus(Guid id, string expected)
    {
        WaitForText(By.Id($"flag-status-{id}"), expected);
        return this;
    }

    public void Toggle(Guid id)
    {
        Click(By.Id($"btn-toggle-flag-{id}"));
        WaitUntil(driver => driver.FindElements(By.Id($"flag-status-{id}")).Any(element => element.Displayed));
    }

    public FeatureFlagFormPage Create()
    {
        Click(By.Id("btn-create-flag"));
        WaitUntil(driver => driver.FindElements(By.Id("flag-form")).Any(element => element.Displayed));
        return new FeatureFlagFormPage(Driver, BaseUrl);
    }

    public FeatureFlagFormPage Edit(string key)
    {
        Click(RowAction("flags-table", key, "btn-edit-flag-"));
        WaitUntil(driver => driver.FindElements(By.Id("flag-form")).Any(element => element.Displayed));
        return new FeatureFlagFormPage(Driver, BaseUrl);
    }

    public FeatureFlagDeletePage Delete(string key)
    {
        Click(RowAction("flags-table", key, "btn-delete-flag-"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-flag-title")).Any(element => element.Displayed));
        return new FeatureFlagDeletePage(Driver, BaseUrl);
    }
}
