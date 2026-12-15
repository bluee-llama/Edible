using Edible.Domain.Enums;

namespace Edible.Web.Utils;

public static class TipoIngredienteUi
{
    public static string GetName(TipoIngrediente tipo) => tipo switch
    {
        TipoIngrediente.bebidas_alcoholicas => "Bebidas alcohólicas",
        TipoIngrediente.grasas_y_aceites_vegetales_y_animales => "Grasas y aceites",
        TipoIngrediente.cafe_cacao_te_e_infusiones => "Café, cacao e infusiones",
        TipoIngrediente.platos_preparados => "Platos preparados",
        TipoIngrediente.pescados_mariscos_anfibios_reptiles_e_invertebrados => "Pescados y mariscos",
        TipoIngrediente.frutas_y_productos_a_base_de_fruta => "Frutas y derivados",
        TipoIngrediente.zumos_y_nectares_de_frutas_y_verduras => "Zumos y néctares",
        TipoIngrediente.cereales_y_productos_a_base_de_cereales => "Cereales y harinas",
        TipoIngrediente.legumbres_frutos_secos_semillas_oleaginosas_y_especias => "Legumbres, frutos secos y especias",
        TipoIngrediente.carne_y_productos_carnicos => "Carne y productos cárnicos",
        TipoIngrediente.leche_y_productos_lacteos => "Lácteos",
        TipoIngrediente.productos_para_dietas_especiales_imitaciones_y_suplementos => "Dietas especiales y suplementos",
        TipoIngrediente.sazonadores_salsas_y_condimentos => "Salsas y condimentos",
        TipoIngrediente.azucar_confiteria_y_postres_dulces_a_base_de_agua => "Azúcar y dulces",
        TipoIngrediente.hortalizas_verduras_y_sus_productos => "Hortalizas y verduras",
        TipoIngrediente.agua_y_bebidas_a_base_de_agua => "Agua y bebidas",
        _ => "Ninguno"
    };

    public static string GetIconClass(TipoIngrediente tipo) => tipo switch
    {
        TipoIngrediente.bebidas_alcoholicas => "bi-cup-straw",
        TipoIngrediente.grasas_y_aceites_vegetales_y_animales => "bi-droplet-half",
        TipoIngrediente.cafe_cacao_te_e_infusiones => "bi-cup-hot",
        TipoIngrediente.platos_preparados => "bi-egg-fried",
        TipoIngrediente.pescados_mariscos_anfibios_reptiles_e_invertebrados => "bi-water",
        TipoIngrediente.frutas_y_productos_a_base_de_fruta => "bi-basket2",
        TipoIngrediente.zumos_y_nectares_de_frutas_y_verduras => "bi-cup-straw",
        TipoIngrediente.cereales_y_productos_a_base_de_cereales => "bi-basket2",
        TipoIngrediente.legumbres_frutos_secos_semillas_oleaginosas_y_especias => "bi-flower1",
        TipoIngrediente.carne_y_productos_carnicos => "bi-egg-fried",
        TipoIngrediente.leche_y_productos_lacteos => "bi-cup",
        TipoIngrediente.productos_para_dietas_especiales_imitaciones_y_suplementos => "bi-stars",
        TipoIngrediente.sazonadores_salsas_y_condimentos => "bi-droplet-fill",
        TipoIngrediente.azucar_confiteria_y_postres_dulces_a_base_de_agua => "bi-cake2",
        TipoIngrediente.hortalizas_verduras_y_sus_productos => "bi-flower2",
        TipoIngrediente.agua_y_bebidas_a_base_de_agua => "bi-droplet",
        _ => "bi-basket2"
    };
}
