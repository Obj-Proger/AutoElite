using AutoElite.Application.Settings;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.Settings;

public class SchoolSettingsProviderTests
{
    [Fact]
    public async Task GetAsync_TwiceInARequestOfASchoolWithoutSettings_CreatesTheDefaultsOnce()
    {
        var repository = new UnsavedRepository();
        var provider = new SchoolSettingsProvider(repository);

        var first = await provider.GetAsync(TestContext.Current.CancellationToken);
        var second = await provider.GetAsync(TestContext.Current.CancellationToken);

        second.Should().BeSameAs(first);
        repository.Added.Should().ContainSingle();
    }

    // A repository like the database before the request is saved: what was added is not read back.
    private sealed class UnsavedRepository : ISchoolSettingsRepository
    {
        public List<SchoolSettings> Added { get; } = [];

        public Task<SchoolSettings?> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult<SchoolSettings?>(null);

        public void Add(SchoolSettings settings) => Added.Add(settings);
    }
}
