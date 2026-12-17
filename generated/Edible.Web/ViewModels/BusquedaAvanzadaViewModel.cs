using Edible.Domain.Enums;

namespace Edible.Web.ViewModels;

// ViewModel manual del filtro Receta.busquedaAvanzada (ReadFilter).
// Los valores 0 / "ninguna" / "ninguno" significan "sin filtrar" (igual que en el repositorio).
public sealed class BusquedaAvanzadaViewModel
{
    public DietaEspecial Dieta { get; set; } = DietaEspecial.ninguna;
    public float NotaMinima { get; set; }
    public int TiempoMin { get; set; }
    public int TiempoMax { get; set; }
    public int TiempoMaximoDisponible { get; set; }
    public int Dificultad { get; set; }
    public Alergenos AlergenoExcluido { get; set; } = Alergenos.ninguno;
    public int IngredienteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<int> IngredientesSeleccionados { get; set; } = new();
    public List<Alergenos> AlergenosSeleccionados { get; set; } = new();
    public bool SoloNevera { get; set; }
    public bool SoloCocinables { get; set; }

    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> IngredienteOptions { get; set; } = new();
    public Dictionary<int, int> ExistenciasNevera { get; set; } = new();

    // false hasta que se envía el formulario o se solicita mostrar todo el catálogo.
    public bool Buscado { get; set; }
    public bool MostrarTodas { get; set; }
    public List<RecetaViewModel> Resultados { get; set; } = new();
}
