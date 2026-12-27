using Xunit;

namespace Fiap.AutoRepair.Auth.IntegrationTests.Fixtures;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<DatabaseFixture> { }
