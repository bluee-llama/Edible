namespace Edible.Tests.Manual;

public sealed class UsuarioPublicProfileSearchTests
{
    [Fact]
    public async Task SearchProfilesAsync_MatchesNormalizedPrefixAndIncludesPrivateProfiles()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var visible = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "Ana Cocina");
        var hidden = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "Ana Privada");
        hidden.Publico = false;
        await scenario.UnitOfWork.UsuarioRepository.SaveAsync(hidden);

        var results = await scenario.UnitOfWork.UsuarioRepository.SearchProfilesAsync(" aN ");
        var shortQueryResults = await scenario.UnitOfWork.UsuarioRepository.SearchProfilesAsync("A");

        Assert.Equal([visible.Id, hidden.Id], results.Select(usuario => usuario.Id));
        Assert.False(results[1].Publico);
        Assert.Empty(shortQueryResults);
    }
}
