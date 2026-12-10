using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace ConfigMaster.UITests.Pages;

/// <summary>
/// Shared explicit-wait helpers. No Thread.Sleep is used anywhere in the suite.
/// </summary>
public abstract class BasePage(IWebDriver driver, string baseUrl)
{
    protected IWebDriver Driver { get; } = driver;

    protected string BaseUrl { get; } = baseUrl.TrimEnd('/');

    private WebDriverWait Wait(int seconds = 10) => new(Driver, TimeSpan.FromSeconds(seconds));

    protected bool WaitUntil(Func<IWebDriver, bool> condition, int seconds = 10) =>
        Wait(seconds).Until(condition);

    protected void Navigate(string path) => Driver.Navigate().GoToUrl(BaseUrl + path);

    protected IWebElement Element(By by)
    {
        return Wait().Until(driver =>
        {
            var element = driver.FindElements(by).FirstOrDefault();
            return element is { Displayed: true } ? element : null;
        })!;
    }

    protected bool IsVisible(By by) =>
        Driver.FindElements(by).Any(element => element.Displayed);

    protected void Click(By by)
    {
        var element = Element(by);
        Wait().Until(_ => element is { Displayed: true, Enabled: true });
        element.Click();
    }

    protected void Type(By by, string text)
    {
        var element = Element(by);
        element.Clear();
        element.SendKeys(text);
    }

    protected string Text(By by) => Element(by).Text;

    protected void SelectByValue(By by, string value)
    {
        var element = Element(by);
        new SelectElement(element).SelectByValue(value);
    }

    protected void WaitForText(By by, string expected, int seconds = 10)
    {
        Wait(seconds).Until(_ =>
        {
            var element = Driver.FindElements(by).FirstOrDefault();
            return element is { Displayed: true }
                   && element.Text.Contains(expected, StringComparison.Ordinal);
        });
    }

    protected void WaitForUrlPart(string value, int seconds = 10)
    {
        Wait(seconds).Until(driver =>
            driver.Url.Contains(value, StringComparison.OrdinalIgnoreCase));
    }

    protected static By RowAction(string tableId, string rowText, string idPrefix) =>
        By.XPath(
            $"//table[@id={XPathLiteral(tableId)}]" +
            $"//tr[.//a[normalize-space(.)={XPathLiteral(rowText)}]]" +
            $"//*[starts-with(@id, {XPathLiteral(idPrefix)})]");

    protected static By RowLink(string tableId, string linkText, string idPrefix) =>
        By.XPath(
            $"//table[@id={XPathLiteral(tableId)}]" +
            $"//a[starts-with(@id, {XPathLiteral(idPrefix)}) " +
            $"and normalize-space(.)={XPathLiteral(linkText)}]");

    private static string XPathLiteral(string value)
    {
        if (!value.Contains('\''))
        {
            return $"'{value}'";
        }

        if (!value.Contains('"'))
        {
            return $"\"{value}\"";
        }

        var parts = value
            .Split('\'')
            .Select(part => $"'{part}'");

        return $"concat({string.Join(", \"'\", ", parts)})";
    }
}
