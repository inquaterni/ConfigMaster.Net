using OpenQA.Selenium;

namespace ConfigMaster.UITests.Pages;

public sealed class ConfigEntriesListPage(IWebDriver driver, string baseUrl) : BasePage(driver, baseUrl)
{
    public ConfigEntriesListPage Open()
    {
        Navigate("/ConfigEntries");
        WaitUntil(driver => driver.FindElements(By.Id("configs-title")).Any(element => element.Displayed));
        return this;
    }

    public ConfigEntriesListPage Search(string query)
    {
        Type(By.Id("configs-search-input"), query);
        Click(By.Id("btn-filter-configs"));
        WaitForUrlPart("q=");
        return this;
    }

    public ConfigEntriesListPage FilterByProject(Guid projectId)
    {
        SelectByValue(By.Id("configs-project-filter"), projectId.ToString());
        Click(By.Id("btn-filter-configs"));
        WaitForUrlPart("projectId=");
        return this;
    }

    public bool HasEntry(string key) =>
        Driver.FindElements(RowLink("configs-table", key, "btn-details-config-")).Count > 0;

    public ConfigEntryFormPage Create()
    {
        Click(By.Id("btn-create-config"));
        WaitUntil(driver => driver.FindElements(By.Id("config-form")).Any(element => element.Displayed));
        return new ConfigEntryFormPage(Driver, BaseUrl);
    }

    public ConfigEntryFormPage Edit(string key)
    {
        Click(RowAction("configs-table", key, "btn-edit-config-"));
        WaitUntil(driver => driver.FindElements(By.Id("config-form")).Any(element => element.Displayed));
        return new ConfigEntryFormPage(Driver, BaseUrl);
    }

    public ConfigEntryDeletePage Delete(string key)
    {
        Click(RowAction("configs-table", key, "btn-delete-config-"));
        WaitUntil(driver => driver.FindElements(By.Id("delete-config-title")).Any(element => element.Displayed));
        return new ConfigEntryDeletePage(Driver, BaseUrl);
    }
}
