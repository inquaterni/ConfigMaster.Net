namespace ConfigMaster.UITests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class UiCollection : ICollectionFixture<AppServerFixture>
{
    public const string Name = "UI";
}
