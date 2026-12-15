using Edible.Application.Abstractions;
using Edible.Application.Exceptions;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
using Edible.Domain;

namespace Edible.Application.Services;

public sealed partial class IngredienteService : ServiceEntity<Ingrediente>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIngredienteRepository _repository;

    public IngredienteService(IUnitOfWork unitOfWork)
        : this(unitOfWork, ownsUnitOfWork: false)
    {
    }

    public IngredienteService(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create(), ownsUnitOfWork: true)
    {
    }

    private IngredienteService(IUnitOfWork unitOfWork, bool ownsUnitOfWork) : base(unitOfWork, unitOfWork.IngredienteRepository, ownsUnitOfWork)
    {
        _unitOfWork = unitOfWork;
        _repository = unitOfWork.IngredienteRepository;
    }

    public Task<Ingrediente> AddIngredienteDefaultAsync(Ingrediente entity) =>
        AddDefaultAsync(entity);

    public Task DeleteIngredienteDefaultAsync(int id) =>
        DeleteDefaultAsync(id);

    public Task<Ingrediente?> ReadOIDIngredienteDefaultAsync(int id) =>
        ReadOIDDefaultAsync(id);

    public Task<IReadOnlyList<Ingrediente>> ReadAllIngredienteDefaultAsync() =>
        ReadAllDefaultAsync();

    public Task<Ingrediente> ModifierIngredienteDefaultAsync(Ingrediente entity) =>
        ModifierDefaultAsync(entity);

    public async Task<Ingrediente> NewAsync(string p_nombre, TipoIngrediente p_tipo, int p_calorias, float p_g_proteinas, float p_g_carbohidratos, float p_g_grasas, float p_g_racion, IReadOnlyList<Alergenos> p_alergenos, IReadOnlyList<DietaEspecial> p_dietaEspecial, string p_unidadMedida = UnidadMedidaIngrediente.Gramos)
    {
        if (!UnidadMedidaIngrediente.EsValida(p_unidadMedida))
            throw new ArgumentOutOfRangeException(nameof(p_unidadMedida), "La unidad de medida debe ser g, ml o ud.");

        Ingrediente entity = new Ingrediente
        {
            Nombre = p_nombre,
            UnidadMedida = p_unidadMedida,
            Tipo = p_tipo,
            Calorias = p_calorias,
            G_proteinas = p_g_proteinas,
            G_carbohidratos = p_g_carbohidratos,
            G_grasas = p_g_grasas,
            G_racion = p_g_racion,
            Alergenos = new List<Alergenos>(p_alergenos),
            DietaEspecial = new List<DietaEspecial>(p_dietaEspecial),
        };

        await _repository.SaveAsync(entity);
        return entity;
    }

    public async Task DestroyAsync(int p_oid)
    {
        Ingrediente entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Ingrediente not found.");
        await _repository.DeleteAsync(entity);
    }

    public async Task ModifyAsync(int p_oid, string p_nombre, TipoIngrediente p_tipo, int p_calorias, float p_g_proteinas, float p_g_carbohidratos, float p_g_grasas, float p_g_racion, IReadOnlyList<Alergenos> p_alergenos, IReadOnlyList<DietaEspecial> p_dietaEspecial, string p_unidadMedida = UnidadMedidaIngrediente.Gramos)
    {
        if (!UnidadMedidaIngrediente.EsValida(p_unidadMedida))
            throw new ArgumentOutOfRangeException(nameof(p_unidadMedida), "La unidad de medida debe ser g, ml o ud.");

        Ingrediente entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Ingrediente not found.");
        var oldUnit = entity.UnidadMedida;
        var unitChanged = !string.Equals(oldUnit, p_unidadMedida, StringComparison.Ordinal);
        if (unitChanged)
            await _unitOfWork.BeginTransactionAsync("Ingrediente.ModifyUnidadMedida");

        entity.Nombre = p_nombre;
        entity.UnidadMedida = p_unidadMedida;
        entity.Tipo = p_tipo;
        entity.Calorias = p_calorias;
        entity.G_proteinas = p_g_proteinas;
        entity.G_carbohidratos = p_g_carbohidratos;
        entity.G_grasas = p_g_grasas;
        entity.G_racion = p_g_racion;
        entity.Alergenos = new List<Alergenos>(p_alergenos);
        entity.DietaEspecial = new List<DietaEspecial>(p_dietaEspecial);

        try
        {
            if (unitChanged)
            {
                var lineas = await _unitOfWork.LineaRecetaRepository.ReadAllAsync();
                foreach (var linea in lineas.Where(item => item.IngredienteCatalogo?.Id == p_oid))
                {
                    linea.CantidadNecesaria = UnidadMedidaIngrediente.ConvertirCantidad(
                        linea.CantidadNecesaria, linea.UnidadMedida, p_unidadMedida, p_g_racion);
                    linea.UnidadMedida = p_unidadMedida;
                }

                var neveraItems = await _unitOfWork.IngredienteNeveraRepository.ReadAllAsync();
                foreach (var item in neveraItems.Where(item => item.IngredienteCatalogo?.Id == p_oid))
                    item.Cantidad = UnidadMedidaIngrediente.ConvertirCantidad(item.Cantidad, oldUnit, p_unidadMedida, p_g_racion);

                var compraItems = await _unitOfWork.IngredienteCompraRepository.ReadAllAsync();
                foreach (var item in compraItems.Where(item => item.IngredienteCatalogo?.Id == p_oid))
                    item.Cantidad = UnidadMedidaIngrediente.ConvertirCantidad(item.Cantidad, oldUnit, p_unidadMedida, p_g_racion);
            }

            await _repository.SaveAsync(entity);
            if (unitChanged)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (unitChanged)
                await _unitOfWork.RollbackAsync();
            throw;
        }
    }

    public async Task<Ingrediente?> ReadOIDAsync(int p_oid)
    {
        return await _repository.ReadAsync(p_oid);
    }

    public async Task<IReadOnlyList<Ingrediente>> ReadAllAsync()
    {
        return await _repository.ReadAllAsync();
    }

}
