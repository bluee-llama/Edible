using Edible.Application.Exceptions;

namespace Edible.Application.Services;

public sealed partial class IngredienteCompraService
{
    public async Task<int> MarcarTodosCompradosAsync(int usuarioId)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync("IngredienteCompraService.MarcarTodosCompradosAsync");

            var usuario = await _unitOfWork.UsuarioRepository.ReadAsync(usuarioId)
                ?? throw new ModelException("El usuario no existe.");
            var listaCompra = usuario.ListaCompra
                ?? throw new ModelException("El usuario no tiene una lista de la compra asociada.");
            if (listaCompra.Id <= 0)
                throw new ModelException("El usuario no tiene una lista de la compra válida.");

            var pendientes = (await _repository.ReadAllAsync())
                .Where(item => item.ListaCompra?.Id == listaCompra.Id && !item.Comprado)
                .ToList();

            foreach (var item in pendientes)
            {
                item.Comprado = true;
                await _repository.SaveAsync(item);
            }

            await _unitOfWork.CommitAsync();
            return pendientes.Count;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException(
                "Application error while executing use case IngredienteCompra.marcarTodosComprados.",
                error);
        }
    }
}
