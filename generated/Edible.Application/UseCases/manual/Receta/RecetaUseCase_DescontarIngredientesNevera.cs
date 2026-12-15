using System.Linq;
using Edible.Application.Exceptions;
using Edible.Domain.Entities;

namespace Edible.Application.UseCases.Receta;

public sealed partial class RecetaUseCase
{
    public async Task<RecetaDescuentoNeveraResult> DescontarIngredientesNeveraAsync(int recetaId, int usuarioId)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync("RecetaUseCase.DescontarIngredientesNeveraAsync");

            var usuario = await _unitOfWork.UsuarioRepository.ReadAsync(usuarioId)
                ?? throw new ModelException($"El usuario con ID {usuarioId} no existe.");
            var nevera = usuario.Nevera
                ?? throw new ModelException($"El usuario con ID {usuarioId} no tiene una nevera asociada.");
            var receta = await _unitOfWork.RecetaRepository.ReadAsync(recetaId)
                ?? throw new ModelException($"La receta con ID {recetaId} no existe.");

            var lineasPorIngrediente = new List<(Ingrediente Ingrediente, int CantidadNecesaria)>();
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

                var cantidadNecesaria = lineas.Aggregate(0, (total, linea) => checked(total + linea.CantidadNecesaria));
                lineasPorIngrediente.Add((ingrediente, cantidadNecesaria));
            }

            var todoElStock = await _unitOfWork.IngredienteNeveraRepository.ReadAllAsync();
            var stockUsuario = todoElStock
                .Where(item => item.Nevera?.Id == nevera.Id && item.Cantidad > 0 && item.IngredienteCatalogo is not null)
                .ToList();
            var descontados = new List<RecetaIngredienteDescontado>();
            var faltantes = new List<RecetaIngredienteFaltante>();
            var eliminadosPorAgotarse = 0;

            foreach (var (ingrediente, cantidadNecesaria) in lineasPorIngrediente)
            {
                var pendiente = cantidadNecesaria;
                foreach (var lote in stockUsuario
                    .Where(item => item.IngredienteCatalogo.Id == ingrediente.Id)
                    .OrderBy(item => item.FechaCaducidad)
                    .ThenBy(item => item.Id))
                {
                    if (pendiente == 0) break;

                    var cantidadConsumida = Math.Min(lote.Cantidad, pendiente);
                    lote.Cantidad -= cantidadConsumida;
                    pendiente -= cantidadConsumida;

                    if (lote.Cantidad == 0)
                    {
                        await _unitOfWork.IngredienteNeveraRepository.DeleteAsync(lote);
                        eliminadosPorAgotarse++;
                    }
                    else
                    {
                        await _unitOfWork.IngredienteNeveraRepository.SaveAsync(lote);
                    }
                }

                var cantidadDescontada = cantidadNecesaria - pendiente;
                if (cantidadDescontada > 0)
                {
                    descontados.Add(new RecetaIngredienteDescontado(
                        ingrediente.Id,
                        ingrediente.Nombre,
                        cantidadDescontada,
                        ingrediente.UnidadMedida));
                }

                if (pendiente > 0)
                {
                    faltantes.Add(new RecetaIngredienteFaltante(
                        ingrediente.Id,
                        ingrediente.Nombre,
                        pendiente,
                        ingrediente.UnidadMedida));
                }
            }

            await _unitOfWork.CommitAsync();
            return new RecetaDescuentoNeveraResult(descontados, eliminadosPorAgotarse, faltantes);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException("Application error while executing use case Receta.descontarIngredientesNevera.", ex);
        }
    }
}
