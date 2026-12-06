using Edible.Web.Utils.Files;
using Edible.Web.ViewModels;

namespace Edible.Web.Controllers;

public partial class RecetaController
{
    private async Task ValidateRecipeUploadsAsync(RecetaViewModel model)
    {
        var cancellationToken = HttpContext.RequestAborted;
        var recipePhotos = new[]
        {
            (model.Foto1Upload, nameof(model.Foto1Upload)),
            (model.Foto2Upload, nameof(model.Foto2Upload)),
            (model.Foto3Upload, nameof(model.Foto3Upload))
        };

        foreach (var (file, field) in recipePhotos)
        {
            if (file is null) continue;
            try
            {
                await _files.ValidateAsync(file, cancellationToken);
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError(field, error.Message);
            }
        }

        for (var index = 0; index < model.Pasos.Count; index++)
        {
            var file = model.Pasos[index].ImagenUpload;
            if (file is null) continue;
            try
            {
                await _files.ValidateAsync(file, cancellationToken);
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError($"Pasos[{index}].ImagenUpload", error.Message);
            }
        }
    }

    private async Task<string?> SaveRecipeImageAsync(
        IFormFile? file,
        int recipeId,
        string slot,
        ICollection<string> savedUploads)
    {
        if (file is null) return null;
        var path = await _files.SaveAsync(file, "Receta", slot, recipeId, HttpContext.RequestAborted);
        savedUploads.Add(path);
        return path;
    }

    private async Task<string?> SaveStepImageAsync(
        IFormFile? file,
        int recipeId,
        int order,
        ICollection<string> savedUploads)
    {
        if (file is null) return null;
        var path = await _files.SaveAsync(file, "Paso", "Imagen", $"{recipeId}-{order}", HttpContext.RequestAborted);
        savedUploads.Add(path);
        return path;
    }
}
