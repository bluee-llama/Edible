using Edible.Application.Exceptions;
using Edible.Domain.Entities;

namespace Edible.Application.UseCases.Receta;

public sealed partial class RecetaUseCase
{
    public async Task<int> AnadirIngredientesAListaCompraAsync(int recetaId, int usuarioId)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync("RecetaUseCase.AnadirIngredientesAListaCompraAsync");

            var usuario = await _unitOfWork.UsuarioRepository.ReadAsync(usuarioId)
                ?? throw new ModelException($"El usuario con ID {usuarioId} no existe.");
            var nevera = usuario.Nevera
                ?? throw new ModelException($"El usuario con ID {usuarioId} no tiene una nevera asociada.");
            var listaCompra = usuario.ListaCompra
                ?? throw new ModelException($"El usuario con ID {usuarioId} no tiene una lista de la compra asociada.");
            var receta = await _unitOfWork.RecetaRepository.ReadAsync(recetaId)
                ?? throw new ModelException($"La receta con ID {recetaId} no existe.");

            if (receta.Lineas.Count == 0)
                throw new ModelException("La receta no tiene ingredientes para añadir a la lista de la compra.");

            var cantidadesPorIngrediente = new List<(Ingrediente Ingrediente, int Cantidad)>();
            foreach (var grupo in receta.Lineas.GroupBy(linea => linea.IngredienteCatalogo?.Id))
            {
                if (grupo.Key is null)
                    throw new ModelException("La receta contiene una línea sin ingrediente asociado.");

                var lineas = grupo.ToList();
                var ingrediente = lineas[0].IngredienteCatalogo;
                if (lineas.Any(linea => linea.CantidadNecesaria <= 0))
                    throw new ModelException($"La cantidad de «{ingrediente.Nombre}» en la receta debe ser mayor que cero.");
                if (lineas.Any(linea => !string.Equals(linea.UnidadMedida, ingrediente.UnidadMedida, StringComparison.Ordinal)))
                    throw new ModelException($"La unidad de medida de «{ingrediente.Nombre}» en la receta no coincide con su unidad de catálogo.");

                var cantidad = lineas.Aggregate(0, (total, linea) => checked(total + linea.CantidadNecesaria));
                cantidadesPorIngrediente.Add((ingrediente, cantidad));
            }

            foreach (var (ingrediente, cantidad) in cantidadesPorIngrediente)
            {
                await _unitOfWork.IngredienteCompraRepository.SaveAsync(new IngredienteCompra
                {
                    Cantidad = cantidad,
                    Comprado = false,
                    Nevera = nevera,
                    ListaCompra = listaCompra,
                    IngredienteCatalogo = ingrediente
                });
            }

            await _unitOfWork.CommitAsync();
            return cantidadesPorIngrediente.Count;
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException("Application error while executing use case Receta.anadirIngredientesAListaCompra.", ex);
        }
    }
}
