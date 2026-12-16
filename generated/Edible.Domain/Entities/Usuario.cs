using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Edible.Domain.Enums;

namespace Edible.Domain.Entities;

public partial class Usuario
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameKey { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Password { get; set; } = string.Empty;
    public bool Publico { get; set; }
    public DietaEspecial Dieta { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string? FotoPerfil { get; set; }
    public IList<Alergenos> Alergenos { get; set; } = new List<Alergenos>();
    public IList<Usuario> Seguidores { get; set; } = new List<Usuario>();
    public IList<Usuario> Seguidos { get; set; } = new List<Usuario>();
    public IList<Comentario> Comentario { get; set; } = new List<Comentario>();
    public Nevera Nevera { get; set; } = null!;
    public ListaCompra ListaCompra { get; set; } = null!;
    public IList<Receta> RecetasSugeridas { get; set; } = new List<Receta>();
    public IList<Receta> RecetasGuardadas { get; set; } = new List<Receta>();
    public IList<Comentario> ComentariosConMeGusta { get; set; } = new List<Comentario>();

    public static string NormalizeName(string? name) =>
        (name ?? string.Empty).Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();

    private bool HasDefaultIdentity() => EqualityComparer<int>.Default.Equals(Id, default);

    public override bool Equals(object? obj) => ReferenceEquals(this, obj) || obj is Usuario other && !HasDefaultIdentity() && !other.HasDefaultIdentity() && EqualityComparer<int>.Default.Equals(Id, other.Id);
    public override int GetHashCode() => HasDefaultIdentity() ? RuntimeHelpers.GetHashCode(this) : EqualityComparer<int>.Default.GetHashCode(Id);
}
