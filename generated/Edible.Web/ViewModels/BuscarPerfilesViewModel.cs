namespace Edible.Web.ViewModels;

public sealed class BuscarPerfilesViewModel
{
    public string Query { get; set; } = string.Empty;
    public bool HasSearched { get; set; }
    public bool QueryTooLong { get; set; }
    public List<PerfilEncontradoViewModel> Resultados { get; set; } = new();
}

public sealed class PerfilEncontradoViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string? FotoPerfil { get; set; }
    public bool EsChef { get; set; }
    public bool Publico { get; set; }
}
