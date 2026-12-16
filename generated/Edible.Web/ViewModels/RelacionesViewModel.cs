namespace Edible.Web.ViewModels;

public sealed class RelacionUsuarioViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? FotoPerfil { get; set; }
    public bool EsChef { get; set; }
}

public sealed class RelacionesViewModel
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? FotoPerfil { get; set; }
    public string PestañaActiva { get; set; } = "seguidores";
    public List<RelacionUsuarioViewModel> Seguidores { get; set; } = new();
    public List<RelacionUsuarioViewModel> Seguidos { get; set; } = new();
}
