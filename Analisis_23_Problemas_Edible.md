# Análisis técnico y plan de solución · 23 cambios importantes en Edible

Informe técnico elaborado tras inspeccionar el código actual del repositorio (`Edible/generated`, tras el commit `065d6bf`). Cada punto detalla **qué está pasando exactamente en el código**, los **archivos y líneas afectadas** y **cómo solucionarlo** de forma limpia y segura.

> [!IMPORTANT]
> **Dependencias clave antes de empezar a tocar código**
> - **#1 (Tema oscuro global)** desbloquea visualmente **#12 (Usuario)**, **#20 (Admin)** y **#23 (Privacidad)** al mapear las variables `--bs-*` de Bootstrap a la paleta EDIBLE en `site.css`.
> - **#2 (Unidad de medida por ingrediente)** conviene hacerlo antes o junto con **#6 (Descontar de nevera)** y **#10 (Volcar a nevera)** para que las cantidades coincidan siempre en la misma unidad.
> - **#17 (Redirigir a Details al crear receta)** debe hacerse junto con **#18 (Bloquear `/Receta` a no-admin)**; si bloqueas `/Receta` antes, los Chefs recibirán un `403 Access Denied` justo al crear o editar una receta.
> - **#16 (Login solo con correo)** requiere rellenar emails en `SeedData.cs` y en `EdibleSchemaUpgrade.cs` **antes** de quitar el fallback por ID numérico, porque hoy todas las cuentas semilla en `Edible.db` tienen `email = NULL`.

---

## Mapa rápido por prioridad y bloque

| Bloque | Problemas incluidos | Estado / Riesgo |
| :--- | :--- | :--- |
| **Bugs críticos y seguridad** | `#15` ✅, `#16` ✅, `#17` ✅, `#18` ✅, `#10`✅ | `#15`, `#16`, `#17` y `#18` resueltos; queda `#10` (ya está resuelto ✅) |
| **Tema oscuro, iconos y UI global** | `#1`, `#7`, `#11`, `#21`, `#22`, `#23` | Falta de contraste en modo oscuro, emojis inconsistentes, spinners duplicados, tarjetas apretadas en móvil |
| **Recetas e ingredientes** | `#2`, `#3`, `#4`, `#5`, `#6`, `#19` | Unidades sin unificar, salto de scroll al añadir, pasos apretados, cierre de receta sin descuento en nevera |
| **Lista de la compra y nevera** | `#8`, `#9`, `#10` | Recargas completas al marcar comprado, lista dividida en 2 bloques, volcado mejorable |
| **Usuario, perfil y Admin** | `#12`, `#13`, `#14`, `#20` | Pantallas de perfil y backoffice aún en Bootstrap azul genérico de HARIA |

> [!WARNING]
> **Incidencia frecuente al ejecutar en local (`MSB3026` / `MSB3021` — archivo bloqueado por `Edible.Web`)**
> Si al ejecutar `dotnet run --project generated/Edible.Web/Edible.Web.csproj` aparece el error *«No se pudo copiar `Edible.Application.dll` / `Edible.Infrastructure.dll` ... El archivo se ha bloqueado por: "Edible.Web (PID)"»*, no es un error de compilación: queda una instancia anterior del servidor abierta en segundo plano.
> **Solución:** cerrar el proceso y volver a arrancar:
> ```powershell
> Stop-Process -Name Edible.Web -Force
> dotnet run --project generated/Edible.Web/Edible.Web.csproj
> ```

---

## 1. Solucionar el tema oscuro

### Qué ocurre exactamente (causa raíz)
El modo oscuro falla en **cuatro frentes** simultáneos:

1. **Parpadeo blanco al cargar (FOUC) y falta de interruptor para anónimos**
   - [_Layout.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_Layout.cshtml#L2) fija `<html data-bs-theme="light">` y [site.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/site.js#L1-L22) solo se ejecuta al final del `<body>`. Cada navegación renderiza primero un fogonazo claro antes de cambiar a oscuro.
   - [_EdibleNavigation.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_EdibleNavigation.cshtml#L109-L115) solo muestra el interruptor `#edibleThemeSwitch` dentro de `@if (autenticado)`: los usuarios sin sesión no pueden cambiar el tema (y si cierran sesión en modo oscuro, quedan atrapados).
2. **Bootstrap sigue en gris frío y azul por defecto**
   - [_Layout.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_Layout.cshtml#L17) usa `bg-body-tertiary` y el `<footer>` ([L34](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_Layout.cshtml#L34)) usa `bg-body`.
   - [site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1532-L1559) define variables `--edible-*`, pero **nunca sobreescribe** `--bs-body-bg`, `--bs-tertiary-bg`, `--bs-secondary-bg`, `--bs-body-color`, `--bs-border-color` ni `--bs-primary`. Además, **11 vistas con tablas** usan `<thead class="table-light">`, que en Bootstrap fuerza fondo blanco y texto negro incluso en modo oscuro.
3. **Hojas CSS sin soporte o con soporte incompleto para `[data-bs-theme="dark"]`**
   - **[site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L20-L1530) (Detalle de receta, Comentarios y Preparación)**: **0 reglas** de modo oscuro. Fija `--recipe-wine: #4f000b`, `background: #fff`, `#faf6f0`, `#f8ecea`, `#f5e4e3` en tarjetas, héroe, botones, pasos y barra de progreso. También tiene dos bugs de contraste en la barra superior: `.edible-brand-link:hover` ([L1582-L1585](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1582-L1585)) y `.edible-nav-create:hover` ([L1654-L1659](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1654-L1659)) usan `var(--edible-dark)` (`#1a080a` en oscuro), quedando casi invisibles sobre `#260e11`, y `.edible-nav-create` usa texto blanco sobre `#ff7f51`.
   - **[create-recipe.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L1-L904) (Crear / Editar receta)**: **0 reglas** de modo oscuro en 904 líneas. Fija `color: #34282a` en inputs ([L140-L142](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L140-L142), [L289](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L289), [L630](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L630)), `background: #fff` en secciones y barra fija móvil en crema `rgba(250, 246, 240, .96)` ([L873](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L873)).
   - **[recipe-search.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L1-L14)**: solo tiene un pequeño bloque oscuro en [L946-L961](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L946-L961), sin redefinir `--recipe-wine`, `--recipe-primary`, `--recipe-cream` ni `--recipe-border`, dejando títulos, `.edible-filter-close` ([L172](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L172)) y `.edible-filter-suggestion` ([L243](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L243)) ilegibles.
4. *(Referencia correcta)* [home-dashboard.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/home-dashboard.css#L30-L44) y [pantry.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/pantry.css#L38-L60) ya implementan correctamente las variables `[data-bs-theme="dark"]`.

### Cómo solucionarlo
1. **Evitar FOUC en `_Layout.cshtml`**: añadir un `<script>` mínimo dentro de `<head>` *antes* de los `<link rel="stylesheet">` que lea `localStorage.getItem("edible-theme")` y aplique `document.documentElement.setAttribute("data-bs-theme", theme)` de forma síncrona; actualizar `<meta name="theme-color">` (`#720026` / `#1a080a`) y mover el interruptor de modo oscuro en `_EdibleNavigation.cshtml` para que salga tanto logueado como sin sesión.
2. **Mapear variables Bootstrap globales en `site.css`**:
   - En `:root, [data-bs-theme="light"]`: `--bs-body-bg: #faf6f0; --bs-tertiary-bg: #faf6f0; --bs-secondary-bg: #ffffff; --bs-primary: #720026; --bs-primary-rgb: 114, 0, 38;`.
   - En `[data-bs-theme="dark"]`: `--bs-body-bg: #1a080a; --bs-tertiary-bg: #1a080a; --bs-secondary-bg: #260e11; --bs-body-color: #faf6f0; --bs-secondary-color: #b8a8a6; --bs-border-color: rgba(250, 246, 240, .14); --bs-primary: #ff7f51; --bs-primary-rgb: 255, 127, 81;`, y regla `[data-bs-theme="dark"] .table-light { --bs-table-bg: var(--edible-surface); --bs-table-color: var(--edible-text); }`.
3. **Añadir bloques `[data-bs-theme="dark"]` completos** en:
   - `site.css` (para `.edible-recipe-page`, `.recipe-section`, `.recipe-step-page`, `.recipe-comment-*`, y arreglar hover de `.edible-brand-link` y `.edible-nav-create` usando `#ff9b54` + texto oscuro `#1a080a`).
   - `create-recipe.css` (redefinir `--create-*`, fondos de tarjetas/inputs/slots y barra móvil `rgba(26, 8, 10, .96)`).
   - `recipe-search.css` (redefinir `--recipe-*` en `[data-bs-theme="dark"] .edible-search-page`, botón primario coral con texto `#1a080a` y backdrop oscuro `rgba(0,0,0,.6)`).

---

## 2. Asignar a cada ingrediente un tipo de medida

### Qué ocurre exactamente (causa raíz)
- [Ingrediente.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/Ingrediente.cs#L7-L27) **no tiene propiedad `UnidadMedida`**.
- [LineaReceta.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/LineaReceta.cs#L10) sí tiene `UnidadMedida` (por defecto `"g"`), pero al crear una receta ([_RecipeForm.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L124-L128) y [create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L88-L102)) el usuario puede elegir libremente `g`, `ml` o `ud` con defecto siempre `"g"`, mientras que [IngredienteNevera.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/IngredienteNevera.cs#L9) e [IngredienteCompra.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/IngredienteCompra.cs#L9) solo guardan `int Cantidad` sin unidad visible.
- En [SeedData.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L167-L189) y [L304-L409](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L304-L409) esto provoca incoherencias: la nevera guarda `2` de Leche o `4` de Yogur mientras las recetas piden `120` de Huevo o `20` de Aceite, y la comparación en [RecetaRepository.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Repositories/RecetaRepository.cs#L215-L216) compara números en bruto (`IngredienteNevera.Cantidad >= LineaReceta.CantidadNecesaria`).

### Cómo solucionarlo
1. **Dominio y BD**:
   - Añadir `public string UnidadMedida { get; set; } = "g";` en [Ingrediente.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/Ingrediente.cs#L7-L27).
   - Mapearla en [EdibleDbContext.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleDbContext.cs#L160-L172) (`unidadMedida`, `DEFAULT 'g'`, `IsRequired()`).
   - Añadir columna en caliente en [EdibleSchemaUpgrade.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleSchemaUpgrade.cs#L14-L45) sobre la tabla `"Ingrediente"` con **backfill automático** de unidades coherentes para los ingredientes existentes (`ml` para Leche, Aceite y bebidas/líquidos; `ud` para Huevo, Yogur, frutas y verduras enteras; `g` para el resto) y actualizar [EdibleSchemaUpgradeTests.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Tests/manual/EdibleSchemaUpgradeTests.cs#L18-L56).
   - Actualizar `hgCatalogo` y `orDefiniciones` en [SeedData.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L167-L409) para sembrar con la unidad canónica.
2. **CRUD de Ingrediente (Admin)**: añadir `UnidadMedida` (`g` / `ml` / `ud`) a `IngredienteViewModel`, `IngredienteAssembler`, `IngredienteController` y sus vistas `Index`/`Details`/`Create`/`Edit`.
3. **Crear / Editar receta**: pasar el mapa `{ id, name, unit }` desde [RecetaController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L469-L498) a `_RecipeForm.cshtml` y `create-recipe.js` para que al añadir un ingrediente **herede automáticamente su unidad fija** (mostrando una etiqueta fija `g`/`ml`/`ud` + `<input type="hidden">` en vez del `<select>` libre, y cantidad inicial `1` si es `ud` o `100` si es `g`/`ml`), validándolo también en servidor.
4. **Nevera, Lista de compra y Volcado**: añadir `UnidadMedida` a `IngredienteNeveraViewModel`, `IngredienteCompraViewModel` y `RecorrerListaCompraViewModel`, mapearla desde `IngredienteCatalogo.UnidadMedida` y mostrarla junto a cada cantidad (`250 g`, `500 ml`, `4 ud`) y junto al campo numérico al crear/editar (usando `data-unit` en el autocompletado).

---

## 3. Quitar el menú numérico cuando añades un ingrediente

### Qué ocurre exactamente (causa raíz)
1. **Ningún CSS del proyecto oculta los spinners nativos del navegador (`▲▼`)** en `<input type="number">`:
   - En [Views/Receta/_RecipeForm.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L122) y [create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L85), el campo de cantidad tiene solo `92px` en escritorio (`66px` en móvil) y el navegador dibuja encima sus flechas numéricas.
   - En [Views/IngredienteNevera/Create.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Create.cshtml#L67-L71), [Edit.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Edit.cshtml#L67-L71), [Views/IngredienteCompra/Create.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Create.cshtml#L65-L69) y [Edit.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Edit.cshtml#L67-L71), además del stepper personalizado `− / +`, siguen saliendo las flechas nativas dentro del `<input type="number">`.
2. **Foco automático indeseado al añadir ingrediente en Receta**: [create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L107) ejecuta `quantity.focus()` al crear la fila, lo que en navegador abre al instante el selector numérico / teclado numérico móvil.

### Cómo solucionarlo
1. **Ocultar globalmente los spinners nativos** en [site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css):
   ```css
   input[type="number"]::-webkit-outer-spin-button,
   input[type="number"]::-webkit-inner-spin-button {
     -webkit-appearance: none;
     margin: 0;
   }
   input[type="number"] {
     -moz-appearance: textfield;
     appearance: textfield;
   }
   ```
2. **Eliminar `quantity.focus()`** en [create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L107) para que al añadir un ingrediente no salte el teclado/menú numérico (complementa el punto **#4**).
3. En `IngredienteNevera/Create` e `IngredienteCompra/Create`, si además se quiere entrada directa limpia (sin stepper cuando se trabajan gramos/ml), dejar un `<input type="number" inputmode="numeric">` limpio acompañado de la etiqueta de unidad (del punto **#2**), o mantener únicamente el stepper `+`/`−` con iconos (punto **#11**) sin spinners duplicados.

---

## 4. Al pulsar `+` ingrediente que no suba para arriba

### Qué ocurre exactamente (causa raíz — 2 sitios distintos)
1. **En Crear/Editar Receta ([create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L107-L146))**:
   - Al elegir un ingrediente de la lista de sugerencias, `createIngredientRow` inserta la nueva fila abajo y llama a `quantity.focus()` ([L107](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L107)), y justo después [L145](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L145) llama a `ingredientSearch.focus()` **sin `{ preventScroll: true }`**, lo que arrastra la página bruscamente hacia arriba de vuelta al buscador.
2. **En Nevera y Lista de la compra ([Views/IngredienteNevera/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Index.cshtml#L283-L303) y [Views/IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L117-L133))**:
   - Los botones `−` y `+` envían un `<form method="post">` tradicional a `CambiarCantidad`, que devuelve un `RedirectToAction(nameof(Index))` ([IngredienteNeveraController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/IngredienteNeveraController.Manual.cs#L146), [IngredienteCompraController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/IngredienteCompraController.Manual.cs#L157)). La recarga completa reinicia el scroll a `0`.

### Cómo solucionarlo
1. **En `create-recipe.js`**: eliminar `quantity.focus()` en [L107](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L107) y cambiar [L145](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L145) a `ingredientSearch.focus({ preventScroll: true });`.
2. **En Nevera y Lista de la compra**: convertir `CambiarCantidad` en envío AJAX con `fetch()` (igual que `ToggleMeGusta` en [Views/Receta/Details.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Details.cshtml#L363-L405)):
   - En ambos controladores, si `Request.Headers["X-Requested-With"] == "XMLHttpRequest"`, devolver `Json(new { ok = true, id = p_oid, cantidad = nuevaCantidad })` sin rellenar `TempData` ni redirigir (manteniendo el redirect como fallback sin JS).
   - En JS, interceptar el `submit` de `.pantry-stepper form`, enviar `new FormData(form)` (lleva el `__RequestVerificationToken`), actualizar el número `.pantry-stepper-value` y el estado `disabled` del botón `−` en el sitio, sin recargar ni mover el scroll.

---

## 5. Margin en los pasos

### Qué ocurre exactamente (causa raíz)
Faltan márgenes y separaciones en **las dos vistas de pasos**:
1. **Preparación paso a paso ([Preparacion.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Preparacion.cshtml#L10-L59) y [site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1433-L1511))**:
   - `.recipe-step-page` ([L1435](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1435)) tiene `margin: 0 auto;` (sin margen superior ni inferior).
   - `.recipe-step-hero-image` ([L1466-L1472](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1466-L1472)) y `.recipe-step-image-placeholder` ([L889-L899](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L889-L899)) no tienen margen vertical (quedan pegados al `<hr>`).
   - `.recipe-step-navigation` ([L1485-L1489](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1485-L1489)) no tiene `margin-top` ni `padding-top`, pegándose a `.recipe-step-description`.
2. **Lista y editor de pasos al crear/editar receta ([_RecipeForm.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L189-L226) y [create-recipe.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L392-L495))**:
   - `.create-recipe-step-list` ([L392](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L392)) tiene `margin: 0`.
   - En móvil ([L844-L848](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L844-L848)), `.create-recipe-step` se comprime a `padding: 9px 7px; gap: 5px;`, dejando los botones pegados al texto, y `.create-recipe-page` ([L785](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L785)) usa márgenes negativos `margin: -4px -2px 0;`.
   - `.create-recipe-step-editor-actions` ([L639](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L639)) no tiene `margin-top`.

### Cómo solucionarlo
- En **site.css**: añadir `margin: 1rem auto 2rem;` en `.recipe-step-page`, `margin: 1.25rem auto 1.5rem;` en `.recipe-step-hero-image` y `.recipe-step-image-placeholder`, ampliar padding de `.recipe-step-description` a `1.25rem 1.5rem` con `margin: 1.5rem 0 1.75rem`, y añadir `margin-top: 1.5rem; padding-top: 1.25rem; border-top: 1px solid var(--recipe-border);` en `.recipe-step-navigation`.
- En **create-recipe.css**: añadir `margin: 12px 0 16px; gap: 12px;` a `.create-recipe-step-list`, aumentar `.create-recipe-step` a `padding: 14px 16px; gap: 12px;` (`12px 10px; gap: 8px;` en móvil), añadir `margin-top: 16px;` a `.create-recipe-step-editor-actions` y eliminar el margen negativo de `.create-recipe-page` en móvil.

---

## 6. Al terminar la receta, botón de «¿Quieres quitar los ingredientes de la nevera?»

### Qué ocurre exactamente (causa raíz)
- En [Preparacion.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Preparacion.cshtml#L52-L57), al llegar al último paso (`!tieneSiguiente`), el botón **Terminar** es un simple enlace `<a>` de vuelta a `Receta/Details`.
- No existe ningún caso de uso ni acción de controlador que descuente ingredientes de la nevera del usuario (los existentes `ComprobarIngredientesDisponibles` y `ComprobarMiNevera` son de solo lectura).

### Cómo solucionarlo
1. **Caso de uso transaccional** (`Edible.Application/UseCases/manual/Receta/RecetaUseCase_DescontarIngredientesNevera.cs`, en `public sealed partial class RecetaUseCase`, siguiendo el patrón de [NeveraUseCase_RecorrerListaCompra.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Application/UseCases/manual/Nevera/NeveraUseCase_RecorrerListaCompra.cs#L16-L88)):
   - Dentro de `BeginTransactionAsync` / `CommitAsync` / `RollbackAsync`, leer la `Receta` con sus `Lineas` y la `Nevera` del usuario.
   - Para cada línea de la receta, buscar los lotes de `IngredienteNevera` coincidentes con `Cantidad > 0`, ordenados por `FechaCaducidad` ascendente (**FEFO**: primero lo que antes caduca).
   - Restar de forma segura sin permitir negativos (`Math.Min(item.Cantidad, pendiente)`): si un lote queda en `0`, eliminarlo con `DeleteAsync(item)`; si sobra, guardar la nueva cantidad con `SaveAsync(item)`. Si falta algún ingrediente en la nevera, no lanzar error: descontar lo que haya y devolver un resumen (`Descontados`, `EliminadosPorAgotarse`, `SinStock`).
2. **Controlador** ([RecetaController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/RecetaController.Manual.cs)):
   - Añadir `[HttpPost][ValidateAntiForgeryToken] public async Task<IActionResult> DescontarIngredientesNevera(int id)` que invoque el caso de uso para `RecetaWebSupport.CurrentUserId(User)`, muestre `TempData["Success"]` (o `TempData["Warning"]` si no había existencias) y redirija a `Details(id)`.
3. **Vista ([Preparacion.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Preparacion.cshtml#L52-L57))**:
   - En el último paso, cambiar el enlace **Terminar** por un `<button data-bs-toggle="modal" data-bs-target="#finishRecipeModal">Terminar</button>` que abra un modal con:
     - Título: *«¡Receta terminada!»*
     - Cuerpo: *«¿Quieres quitar los ingredientes usados de tu nevera?»* (con el listado breve de ingredientes y cantidades de la receta).
     - Botones: primario (`POST DescontarIngredientesNevera`) **«Sí, quitar de la nevera»** a la izquierda y secundario (`<a asp-action="Details">`) **«No, volver a la receta»** a la derecha.
4. **Tests**: añadir pruebas en [RecetaTests.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Tests/manual/RecetaTests.cs) para descuento completo, eliminación al llegar a 0, varios lotes FEFO y stock parcial.

---

## 7. Cambiar emojis por iconos

### Qué ocurre exactamente (causa raíz)
Hay emojis Unicode repartidos en **8 archivos** (que se renderizan distinto según Windows/macOS/Android y no respetan el color del tema):

| Archivo y líneas | Emojis encontrados | Sustitución recomendada |
| :--- | :--- | :--- |
| [Views/Home/_RecetaCarousel.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Home/_RecetaCarousel.cshtml#L49-L53) | `🌶️`, `🍓` | SVG inline reutilizable de guindilla (ya existe uno en [_RecipeForm.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L245-L255)) + SVG de fresa (o `bi-star-fill`) |
| [Views/Receta/BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L66-L282) | `🥕`, `🦐`, `⭐`, `🌶️`, `🍽️`, `🍓`, `🍲` (+ `×`/`✓`/`━` en L251) | `bi-basket2`, `bi-exclamation-triangle`, `bi-award`, SVG guindilla, `bi-image`, SVG fresa, `bi-search` (+ `bi-x-lg`, `bi-check-lg`, `bi-dash-lg`) |
| [Views/Receta/Details.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Details.cshtml#L106-L198) | `🍓`, `🌶️`, `🍌` | SVG fresa, SVG guindilla, `bi-heart-pulse` (o `bi-clipboard2-pulse`) |
| [Views/Receta/_ComentariosReceta.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_ComentariosReceta.cshtml#L46-L80) | `🍓` | SVG fresa (o `bi-star-fill` / `bi-star`) |
| [Views/IngredienteNevera/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Index.cshtml#L48-L64) y [FiltrarNevera.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/FiltrarNevera.cshtml#L35-L51) | 17 emojis de categorías (`🍷`, `🫒`, `☕`, `🍽️`, `🐟`, `🍎`, `🧃`, `🌾`, `🫘`, `🥩`, `🥛`, `✨`, `🧂`, `🍯`, `🥦`, `💧`, `🥗`) | Helper compartido en C# que devuelva clases de Bootstrap Icons (`bi-cup-straw`, `bi-droplet-half`, `bi-cup-hot`, `bi-egg-fried`, `bi-water`, `bi-basket2`, `bi-fire`, `bi-cup`, `bi-stars`, `bi-cake2`, `bi-droplet-fill`, etc.) usando `<i class="bi @clase">` |
| [_PerfilExtras.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_PerfilExtras.cshtml#L69) y [_RecetaMiniList.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_RecetaMiniList.cshtml#L18) | `★` | `<i class="bi bi-star-fill">` o SVG fresa |
| [create-recipe.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L732) | `＋` (signo fullwidth en `content`) | Mover a HTML con `<i class="bi bi-plus-lg">` |

### Cómo solucionarlo
1. **Extraer un sprite SVG mínimo** (en `_Layout.cshtml` o parcial `_EdibleIcons.cshtml`) con los 2 iconos propios de la marca que no existen en Bootstrap Icons: `icon-chili` (ya dibujado en `_RecipeForm.cshtml`) e `icon-strawberry` (usando `currentColor` / variables CSS para adaptarse a claro y oscuro).
2. Sustituir el resto de emojis por clases de **Bootstrap Icons** (`bootstrap-icons@1.13.2`, ya cargado en `_Layout.cshtml:12`).
3. Centralizar el mapeo `TipoIngrediente -> icono y nombre en español` en una clase estática (`Utils/TipoIngredienteUi.cs`) para no duplicarlo entre `Nevera/Index`, `FiltrarNevera` y `Details`.

---

## 8. Al pulsar que algo está comprado, que no se actualice la página

### Qué ocurre exactamente (causa raíz)
- En [Views/IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L97-L105) y [L172-L180](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L172-L180), marcar/desmarcar comprado es un `<form method="post">` tradicional.
- En [IngredienteCompraController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/IngredienteCompraController.Manual.cs#L65-L123), `MarcarComprado` y `DesmarcarComprado` siempre devuelven `RedirectToAction(nameof(Index))`, recargando toda la página.

### Cómo solucionarlo
1. **Backend ([IngredienteCompraController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/IngredienteCompraController.Manual.cs))**:
   - Detectar peticiones AJAX (`Request.Headers["X-Requested-With"] == "XMLHttpRequest"`), manteniendo `[HttpPost]` y `[ValidateAntiForgeryToken]`.
   - En modo AJAX, no escribir en `TempData["Success"]` (evita alertas atrasadas al cambiar de página), recalcular los contadores (`pendientes`, `comprados`) y devolver `Json(new { ok = true, id = p_oid, comprado = true/false, nextAction = Url.Action(...), pendientes, comprados })`. En caso de `ModelException`, devolver `BadRequest(new { ok = false, error = ... })`.
2. **Frontend ([Views/IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml))**:
   - Renderizar siempre el banner `.pantry-volcar-banner` (con `hidden="@(compradosCount == 0)"`) para poder mostrarlo/ocultarlo al vuelo.
   - Interceptar el `submit` de `.pantry-shop-check-form` con `fetch(form.action, { method: "POST", body: new FormData(form), headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" } })`.
   - Deshabilitar el botón mientras responde la petición (evita doble clic concurrente contra el `ModelException` de estado repetido).
   - Al recibir el JSON: alternar `.is-bought` en la fila, `.is-checked` en el botón, cambiar `form.action` a `result.nextAction` y actualizar el contador superior, la barra resumen y el botón **«Volcar a mi nevera (N)»** sin recargar la página.

---

## 9. Que la lista de compra no se separe en comprados y no comprados, todo en la misma lista

### Qué ocurre exactamente (causa raíz)
La separación ocurre en **dos sitios**:
1. [IngredienteCompraController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/IngredienteCompraController.cs#L43-L47) ordena por `.OrderBy(e => e.Comprado).ThenBy(e => e.IngredienteCatalogo?.Nombre)`, moviendo siempre los comprados al final.
2. [Views/IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L9-L10) divide el modelo en dos listas (`pendientes` y `comprados`), pinta una `<ul>` arriba ([L87-L151](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L87-L151)), un separador `.pantry-section-divider` «Comprados» ([L154-L162](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L154-L162)) y una segunda `<ul>` abajo ([L164-L226](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L164-L226)).

### Cómo solucionarlo
1. **Controlador ([IngredienteCompraController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/IngredienteCompraController.cs#L40-L48))**: quitar `.OrderBy(e => e.Comprado)` y ordenar de forma estable independiente del estado (p. ej. `.OrderBy(e => e.IngredienteCatalogo?.Nombre).ThenBy(e => e.Id)`), tanto para usuario como para admin.
2. **Vista ([Views/IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml))**:
   - Unificar las dos listas y eliminar `.pantry-section-divider`: renderizar una **única** `<ul class="pantry-list">` recorriendo `@foreach (var item in lista)`.
   - Mantener los estilos condicionales en cada fila (`is-bought`, `is-checked`, acción `MarcarComprado` vs `DesmarcarComprado`): al marcar un producto (junto con el punto **#8**), simplemente se tacha y marca en su misma posición sin saltar de bloque.

---

## 10. ✅ RESUELTO  Revisar ventana «Volcar a mi nevera»

### Qué ocurre exactamente (problemas detectados en la revisión)
1. **Bug grave de lógica — mezcla productos recién comprados con stock CADUCADO**:
   - En [NeveraUseCase_RecorrerListaCompra.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Application/UseCases/manual/Nevera/NeveraUseCase_RecorrerListaCompra.cs#L50-L56), `FirstOrDefault(...)` suma la cantidad nueva al primer lote con el mismo `IngredienteCatalogo.Id` **sin comprobar `FechaCaducidad`**.
   - Se reproduce directamente con los datos de prueba (`marta` tiene *Leche Entera* caducada hace 3 días en [SeedData.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L304-L310) y *Leche Entera* comprada ×3 en [L332](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L332)): al volcar, la leche recién comprada se suma al lote caducado y queda marcada como caducada.
2. **Inconsistencia en fecha de caducidad por defecto**:
   - [NeveraUseCase_RecorrerListaCompra.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Application/UseCases/manual/Nevera/NeveraUseCase_RecorrerListaCompra.cs#L62) asigna `DateTime.UtcNow.AddDays(7)` (UTC con hora), mientras `IngredienteNeveraController` y las vistas usan `DateTime.Today.AddDays(7)` (fecha local). Además, la vista nunca avisa al usuario de que los productos nuevos recibirán `+7 días` de caducidad.
3. **Flujo posterior al volcado poco práctico**:
   - Al pulsar «Volcar a mi nevera (N)» desde la Lista de la compra, [NeveraController.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/manual/NeveraController.Manual.cs#L81) redirige siempre a `Nevera/RecorrerListaCompra`, dejando al usuario en una pantalla con `0 listos` y el botón principal deshabilitado, en vez de llevarlo a su Nevera actualizada (o destacar el acceso).
4. **Detalles visuales y de borde en [RecorrerListaCompra.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Nevera/RecorrerListaCompra.cshtml)**:
   - La columna 2 («Stock actual en tu nevera», [L118-L129](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Nevera/RecorrerListaCompra.cshtml#L118-L129)) no muestra insignias de estado (`Caducado`/`Cerca`/`Perfecto`), ni previsualiza qué va a pasar (`+3 → total 5` vs `Nuevo · caduca dd/MM/yyyy`).
   - Cuando `TotalComprados == 0`, solo se ve un botón deshabilitado sin indicar al usuario que primero debe marcar productos en su lista.
   - En [pantry.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/pantry.css#L822-L845), `.pantry-compare-row` necesita `flex-wrap: wrap` en móviles muy estrechos; y los botones de enlace usan tres nombres distintos entre vistas (*«Resumen de volcado»*, *«Volcar a mi nevera»*, *«Volcar lista de compra»*).
   - En modo Admin ([L43](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Nevera/RecorrerListaCompra.cshtml#L43)), el `<select>` ya hace `onchange="this.form.submit()"`, por lo que el botón «Ver estado» sobra.

### Cómo solucionarlo
1. **Corregir la fusión de stock en `NeveraUseCase_RecorrerListaCompra.cs`**: buscar `existente` filtrando solo lotes **no caducados** (`i.FechaCaducidad.Date >= DateTime.Today`) ordenados por fecha de caducidad más lejana; si solo existe un lote caducado, crear una fila nueva con `DateTime.Today.AddDays(7)` (o con `IngredienteCatalogo` guardado contra nulos).
2. **Mejorar la vista `RecorrerListaCompra.cshtml`**: mostrar el estado de caducidad en la columna 2, indicar claramente el efecto del volcado (qué se suma y qué se crea nuevo con caducidad estimada `+7 días`), añadir aviso claro si `TotalComprados == 0` con CTA directa a la Lista, añadir `flex-wrap: wrap` y unificar el texto del botón en toda la app (*«Volcar a mi nevera»*).
3. **Mejorar la redirección en `NeveraController.Manual.cs`**: para usuarios normales (no admin), redirigir tras un volcado exitoso a `IngredienteNevera/Index` con `TempData["Success"]` indicando cuántos productos se volcaron (o mantener al admin en la comparativa de ese usuario).

---

## 11. Sustituir todas las flechas de sumar y restar por iconos de `+` y `-`

### Qué ocurre exactamente (causa raíz)
- Todas las entradas `<input type="number">` muestran las **flechas nativas `▲▼`** del navegador porque no hay CSS para ocultarlas.
- Los steppers actuales de Nevera y Lista ([IngredienteNevera/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Index.cshtml#L290-L301), [IngredienteCompra/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteCompra/Index.cshtml#L122-L131), `Create`/`Edit`) usan caracteres de texto `−` / `+` en vez de iconos uniformes, y siguen mostrando `▲▼` dentro del `<input>` en `Create`/`Edit`.
- Los siguientes campos numéricos **no tienen botones `+`/`−`** y dependen totalmente de las flechas `▲▼`:
  - [Views/Receta/_RecipeForm.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L122) y [create-recipe.js](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/js/create-recipe.js#L85) (`CantidadNecesaria`), más `Raciones` ([L266](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L266)) y `TiempoRealizacion` ([L275](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/_RecipeForm.cshtml#L275)).
  - [Views/Receta/BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L174-L184) (`#time-min-number`, `#time-max-number`).
  - Formularios de Admin (`Ingrediente/Create|Edit` Calorías, `Comentario/Create|Edit` Valoración, `LineaReceta/Create|Edit`).

### Cómo solucionarlo
1. **Ocultar `▲▼` globalmente** en `site.css` (regla del punto **#3**).
2. **Crear un componente reutilizable `.edible-stepper`** en `site.css` + **un único listener delegado en `wwwroot/js/site.js`** (escuchando clics en `[data-qty-minus]` y `[data-qty-plus]`):
   - Lee `min`, `max` y `step` del `<input type="number">` hermano, actualiza el valor y dispara los eventos `input` y `change` (así el deslizador de tiempo de `BusquedaAvanzada` y las filas dinámicas de `create-recipe.js` se sincronizan solos).
3. **Sustituir los textos `−`/`+` por iconos Bootstrap** `<i class="bi bi-dash-lg" aria-hidden="true"></i>` y `<i class="bi bi-plus-lg" aria-hidden="true"></i>` en Nevera, Lista de la compra, `Raciones`, `TiempoRealizacion`, filtro de tiempo de `BusquedaAvanzada` y formularios numéricos (teniendo en cuenta el punto **#3** para no sobrecargar la cantidad de ingrediente si ahí se prefiere solo input numérico limpio).

---

## 12. Todas las páginas relacionadas con Usuario

### Qué ocurre exactamente (inventario real)
- **Ya diseñadas con estética EDIBLE**:
  - [Account/Login.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Account/Login.cshtml) (falta ojo de mostrar/ocultar contraseña y quitar aviso de ID numérico — ver **#16**).
  - [Usuario/Register.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/Register.cshtml) (recién estilizada en `065d6bf`; falta ojo de contraseña y actualizar el `TempData` de [UsuarioController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/UsuarioController.cs#L219) que aún habla de ID numérico).
- **Aún en Bootstrap genérico de HARIA (sin diseño EDIBLE ni fieles a los mockups `CU-03` / `CU-09`)**:
  - [Usuario/Details.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/Details.cshtml): subtítulo en inglés (`L14`), expone IDs internos de `Nevera` y `ListaCompra` (`L26-L29`), sin avatar circular ni cabecera de perfil.
  - [Usuario/Edit.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/Edit.cshtml): formulario genérico, muestra IDs deshabilitados de Nevera/ListaCompra, sin subida de foto (**#13**) y **bug en el botón Cancelar** ([L64](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/Edit.cshtml#L64)): enlaza a `Usuario/Index` (solo Admin → provoca **403 Access Denied** para usuarios normales).
  - [Usuario/PerfilPublico.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/PerfilPublico.cshtml): tarjeta azul genérica, sin avatar circular, lista de texto sin fotos y oculta el título de recetas cuando hay 0 (**#14**).
  - [_PerfilExtras.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_PerfilExtras.cshtml) y [_RecetaMiniList.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_RecetaMiniList.cshtml): listas planas sin foto de receta (aunque `FotoUrl` ya existe en `RecetaResumenViewModel`), y `_PerfilExtras.cshtml:49` oculta los comentarios a los Chefs (`@if (!Model.EsChef)`).
  - [Receta/MisRecetas.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/MisRecetas.cshtml) (reutilizada también por `/Receta/Guardadas`, donde erróneamente muestra el botón «Crear receta» en [L14](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/MisRecetas.cshtml#L14)).
  - [Account/AccessDenied.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Account/AccessDenied.cshtml) y vistas admin de `Usuario` (`Index`, `Create`, `Delete`) y `Chef` (`Index`, `Details`, `Create`, `Edit`, `Delete`).

### Cómo solucionarlo
1. Crear `wwwroot/css/profile.css` (con tokens `--edible-*`, modo claro y oscuro) para unificar todo el bloque de Usuario/Perfil.
2. **Rediseñar `Usuario/Details.cshtml` (Mi Perfil, `CU-03`)**: cabecera con avatar circular (foto o inicial), nombre, correo, insignias de rol/dieta/visibilidad (público/privado), botones EDIBLE (*Editar perfil* + interruptor o botón de privacidad), ocultando los IDs técnicos de `Nevera`/`ListaCompra` salvo para Admin, y traducción al español.
3. **Rediseñar `Usuario/Edit.cshtml`**: formulario EDIBLE con subida de foto (**#13**), selector de dieta legible en español, interruptor `EsChef`/`Publico`, ocultar campos técnicos a no-admin y corregir `Cancelar` para que vuelva a `Details(Model.Id)` en usuarios normales.
4. **Rediseñar `_PerfilExtras.cshtml`, `PerfilPublico.cshtml`, `MisRecetas.cshtml` y `Guardadas`**: sustituir la lista plana por tarjetas visuales de receta con foto (reutilizando el estilo de tarjeta/carrusel de Inicio), mostrar la sección de comentarios también a Chefs y separar/condicionar el botón «Crear receta» para que solo salga en *Mis recetas*.
5. Estilizar `Account/AccessDenied.cshtml` con la paleta EDIBLE y añadir botón de mostrar/ocultar contraseña en `Login.cshtml` y `Register.cshtml`.

---

## 13. El usuario se puede modificar la foto de perfil

### Qué ocurre exactamente (causa raíz)
- [Usuario.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/Usuario.cs#L7-L21) no tiene propiedad de foto de perfil, aunque el proyecto **ya dispone de toda la infraestructura de subida segura de imágenes** en [HariaWebFileStorage.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Utils/Files/HariaWebFileStorage.cs#L79-L132) (validación de tamaño ≤ 5 MB, extensión `.png`/`.jpg`/`.jpeg`, MIME, *magic bytes*, guardado en `wwwroot/uploads/` y limpieza en rollback/reemplazo).

### Cómo solucionarlo (paso a paso de extremo a extremo)
1. **Entidad y BD**:
   - Añadir `public string? FotoPerfil { get; set; }` en [Usuario.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Domain/Entities/Usuario.cs#L7-L21) y mapearla en [EdibleDbContext.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleDbContext.cs#L31-L58) (`fotoPerfil`, nullable).
   - Añadir `AddColumnIfMissingAsync(connection, "Usuario", userColumns, "fotoPerfil", "TEXT NULL", cancellationToken)` en [EdibleSchemaUpgrade.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleSchemaUpgrade.cs#L37-L39) para que la BD existente se actualice sola al arrancar.
2. **ViewModels, Assemblers y Claims**:
   - Añadir `FotoPerfil` (`[BindNever]`), `IFormFile? FotoPerfilUpload` y `bool EliminarFotoPerfil` a `UsuarioViewModel` (y `ChefViewModel`), y `FotoPerfil` a `PerfilExtrasViewModel` y `ChefDestacadoViewModel` (rellenados en `UsuarioAssembler` y `UsuarioWebSupport`).
   - Guardar el claim `"FotoPerfil"` en [HariaWebAuthentication.Manual.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Utils/Security/HariaWebAuthentication.Manual.cs#L29-L37) + helper `GetFotoPerfil(this ClaimsPrincipal)` para que el avatar de la barra superior se actualice al instante tras guardar (añadiendo también el refresco de cookie en `ChefController.Edit` como ya hace `UsuarioController.Edit:307-314`).
3. **Controlador ([UsuarioController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/UsuarioController.cs#L245-L318))**:
   - Inyectar `IWebFileStorage`, validar `FotoPerfilUpload` con `_files.ValidateAsync(...)`, guardar con `_files.SaveAsync(file, "Usuario", "FotoPerfil", id, ct)` dentro de la transacción, borrar el archivo nuevo si hay rollback (`DeleteNewAsync`), borrar el anterior tras el commit (`DeleteReplacedAsync`) y limpiar también en `DeleteConfirmed`.
4. **Vistas**:
   - En `Usuario/Edit.cshtml` añadir `enctype="multipart/form-data"`, previsualización circular en vivo, `<input type="file" accept="image/png,image/jpeg">` y opción «Quitar foto».
   - Mostrar la imagen (`object-fit: cover; border-radius: 50%;`, con fallback al icono `bi-person`) en `_EdibleNavigation.cshtml` (`.edible-avatar`), `Usuario/Details.cshtml`, `Usuario/PerfilPublico.cshtml`, `Home/Index.cshtml` (`.edible-chef-avatar`) y opcionalmente en autor de recetas y comentarios.

---

## 14. Que en un chef salga «Mis recetas» aunque esté vacío

### Qué ocurre exactamente (causa raíz)
- En [Views/Usuario/PerfilPublico.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/PerfilPublico.cshtml#L28-L40), cuando `Model.EsChef` es `true` pero `Model.Publicadas.Count == 0`, entra en `else if (Model.Publicadas.Count == 0)` y **se salta el encabezado `<h2>`** de la sección (solo imprime un párrafo suelto).
- En [_PerfilExtras.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_PerfilExtras.cshtml#L10-L31) (usado en `Usuario/Details.cshtml`) y en [Receta/MisRecetas.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/MisRecetas.cshtml#L1-L29) el bloque sí se renderiza cuando está vacío, aunque conviene mejorar su estado vacío con CTA directa a **«Crear receta»** y revisar si también queréis mostrar la fila **«Mis recetas»** en `Home/Index.cshtml` cuando `Model.EsChef` es `true`.
- Además, en [Views/Usuario/Create.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/Create.cshtml) falta el checkbox `EsChef` (pese a que `UsuarioController.cs:114` ya lo soporta).

### Cómo solucionarlo
1. En [PerfilPublico.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Usuario/PerfilPublico.cshtml#L28-L40): renderizar siempre la cabecera `<h2>@(esPropio ? "Mis recetas" : "Recetas publicadas") (@Model.Publicadas.Count)</h2>` dentro de `@if (Model.EsChef)` y poner dentro el estado vacío accionable cuando `Model.Publicadas.Count == 0`.
2. En [_PerfilExtras.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_PerfilExtras.cshtml#L10-L31): mantener siempre visible la tarjeta **«Mis recetas (0)»** para todo `Chef` con botón **«Publicar tu primera receta»** si está vacía (y en `Home/Index.cshtml`, opcionalmente añadir el carrusel «Mis recetas» para `Model.EsChef` con el mismo estado vacío).

---

## 15. ✅ RESUELTO · Hay un «Sample» que hace que explote la web si lo borras

### Qué ocurre exactamente (causa raíz verificada en `Edible.db`)
Los registros que hacen explotar la web con **HTTP 500 (`SqliteException Error 19: FOREIGN KEY constraint failed`)** al borrarlos son **`Sample Receta Nombre` (Id 1)** —y por cascada **`Sample Chef Name` (Id 2)** y su `Nevera`/`ListaCompra`—:

1. [SeedData.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L104) crea el **único** `IngredienteNevera` de toda la base de datos que tiene `RecetaId = 1` (todos los demás ingredientes de nevera tienen `RecetaId = NULL`).
2. [EdibleDbContext.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleDbContext.cs#L349-L353) configura la relación `Receta -> IngredientesDisponibles` con `.IsRequired(false)` pero **sin `.OnDelete(...)`**, lo que en SQLite genera la única clave foránea sin `ON DELETE CASCADE` ni `ON DELETE SET NULL` (`FK_IngredienteNevera_Receta_RecetaId`, comportamiento `NO ACTION` / `RESTRICT`).
3. [RecetaRepository.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Repositories/RecetaRepository.cs#L57-L75) no carga `.Include(r => r.IngredientesDisponibles)` en `ReadAsync`, por lo que EF Core nunca pone a `NULL` ese `RecetaId` antes del `DELETE FROM Receta`. Al borrar `Sample Chef Name`, el `ON DELETE CASCADE` intenta borrar `Sample Receta Nombre` y choca contra la misma restricción.
4. Ningún `DeleteConfirmed` (excepto `ComentarioController`) envuelve `DestroyAsync(id)` en `try/catch`, por lo que la excepción sube sin controlar y tumba la petición con un error 500.

### Cómo solucionarlo
1. **Esquema EF Core ([EdibleDbContext.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleDbContext.cs#L349-L353))**: añadir `.OnDelete(DeleteBehavior.SetNull)` para bases de datos nuevas.
2. **Arreglo inmediato compatible con la `Edible.db` actual (sin recrear la BD)**:
   - En [RecetaRepository.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Repositories/RecetaRepository.cs#L112-L122) (`DeleteAsync`): antes de borrar la receta, desvincular cualquier `IngredienteNevera` que la referencie (`UPDATE "IngredienteNevera" SET "RecetaId" = NULL WHERE "RecetaId" = {entity.Id}`).
   - En `ChefRepository.DeleteAsync`, `UsuarioRepository.DeleteAsync`, `NeveraRepository.DeleteAsync` y `ListaCompraRepository.DeleteAsync`: antes de borrar, ejecutar el mismo `UPDATE "IngredienteNevera" SET "RecetaId" = NULL WHERE "RecetaId" IN (SELECT "id" FROM "Receta" WHERE "ChefId" = ...)` porque las cascadas de SQLite saltan `RecetaRepository.DeleteAsync`.
3. **Protección defensiva en controladores**: envolver `DestroyAsync(id)` en `try/catch` en todos los `DeleteConfirmed` (`Receta`, `Chef`, `Usuario`, `Ingrediente`, `Nevera`, `ListaCompra`, `Paso`, `LineaReceta`) para devolver un mensaje limpio en `TempData["Error"]` en vez de un 500 si ocurriera cualquier restricción futura.

---

## 16. ✅ RESUELTO · Que solo puedas logearte con correo

### Qué ocurre exactamente (causa raíz y peligro de bloqueo)
1. [AccountController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/AccountController.cs#L41-L47) tiene un fallback explícito: si `ReadByEmailAsync(model.Email)` devuelve `null` y el texto es un entero, intenta `ReadAsync(legacyId)`.
2. [LoginViewModel.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/ViewModels/LoginViewModel.cs#L11-L14) no tiene atributo `[EmailAddress]`, [Views/Account/Login.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Account/Login.cshtml#L21-L24) usa `type="text"` con la pista del identificador numérico, y [UsuarioController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/UsuarioController.cs#L219) aún muestra *"Tu identificador para iniciar sesión es {Id}"* tras registrarse.
3. **Peligro detectado en `Edible.db` y `SeedData.cs`**: todas las cuentas semilla (`marta`, `chef_pepe`, `chef_ana`, `admin`, `Sample...`) tienen actualmente **`email = NULL`**. Si se quita el fallback sin asignarles email antes, **nadie podrá entrar con las cuentas de prueba ni con `admin`**.

### Cómo solucionarlo
1. **Rellenar correos en semilla y BD existente (primero)**:
   - En [SeedData.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/InitializeDB/SeedData.cs#L42-L236): asignar correos válidos (`marta@edible.com`, `chef_pepe@edible.com`, `chef_ana@edible.com`, `admin@edible.com`, `sample.usuario@edible.com`, `sample.chef@edible.com`) y actualizar `README.md`.
   - En [EdibleSchemaUpgrade.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Infrastructure/Data/EdibleSchemaUpgrade.cs): añadir un backfill idempotente al arrancar para usuarios con `email IS NULL OR TRIM(email) = ''` (mapeando `admin`, `marta`, `chef_pepe`, `chef_ana` y `usuario{id}@edible.com` para otros antiguos).
2. **Eliminar el acceso por ID numérico**:
   - Borrar el bloque `int.TryParse` / `ReadAsync(legacyId)` de [AccountController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/AccountController.cs#L41-L47) y buscar solo con `ReadByEmailAsync(model.Email.Trim())`.
   - Añadir `[EmailAddress(ErrorMessage = "Debes indicar un correo electrónico válido.")]` en [LoginViewModel.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/ViewModels/LoginViewModel.cs#L11-L14).
   - Cambiar `type="text"` por `type="email"` (`autocomplete="email"`) y borrar la pista del ID numérico en [Login.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Account/Login.cshtml#L21-L24), y limpiar el mensaje de registro en [UsuarioController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/UsuarioController.cs#L219).

---

## 17. ✅ RESUELTO · Que te redirija a la receta al crearla

### Qué ocurre exactamente (causa raíz)
- En [RecetaController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L205), el `POST Create` termina con `return RedirectToAction(nameof(Index));` (además, `var entity` se declara dentro del `try` en [L173](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L173), fuera del alcance de `L205`).
- *(Nota)*: el `POST Edit` en [L359](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L359) también redirige a `Index`, lo que conviene cambiar igual a `Details`.

### Cómo solucionarlo
1. Declarar `int createdId = 0;` antes del `try` en [RecetaController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L160) y asignar `createdId = entity.Id;` tras crearla (`L173`).
2. Cambiar [L205](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L205) a:
   ```csharp
   TempData["Success"] = "Receta publicada.";
   return RedirectToAction(nameof(Details), new { id = createdId });
   ```
3. Hacer lo mismo en `POST Edit` ([L359](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L359)): `return RedirectToAction(nameof(Details), new { id });` (y en `DeleteConfirmed` [L393](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L393), redirigir a `MisRecetas` si el usuario no es `Administrador`).

---

## 18. ✅ RESUELTO · Las URLs de la base de datos solo pueda acceder `Administrador` (ej: `/Receta`)

### Qué ocurre exactamente (auditoría de seguridad por controlador)
Actualmente cualquier usuario autenticado puede entrar por URL a listados y formularios internos de BD — incluyendo **dos vulnerabilidades IDOR graves** donde un usuario normal puede editar o borrar la `Nevera` o `ListaCompra` de otro usuario:

| Controlador | URLs expuestas hoy a no-Admin | Fix exacto (`[Authorize(Roles = "Administrador")]`) |
| :--- | :--- | :--- |
| [RecetaController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/RecetaController.cs#L16) | `GET /Receta` (`Index`, L39) | Añadir `[Authorize(Roles = "Administrador")]` en `Index`. Mantener `Details`, búsquedas, `Preparacion`, `Guardadas`, etc. para usuarios y `Create`/`Edit`/`Delete`/`MisRecetas` para `Chef,Administrador`. Actualizar enlaces/redirecciones a `Index` en `Create`/`Edit`/`Delete`, `_RecipeForm.cshtml`, `Delete.cshtml` y `BuscarNombre.cshtml`. |
| [IngredienteController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/IngredienteController.cs#L15) | **Todas** (`/Ingrediente`, `Create`, `Edit`, `Delete`) | Poner `[Authorize(Roles = "Administrador")]` a nivel de clase. |
| [PasoController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/PasoController.cs#L15) | **Todas** (`/Paso`, `Create`, `Edit`, `Delete`) | Poner `[Authorize(Roles = "Administrador")]` a nivel de clase. |
| [LineaRecetaController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/LineaRecetaController.cs#L15) | **Todas** (`/LineaReceta`, `Create`, `Edit`, `Delete`) | Poner `[Authorize(Roles = "Administrador")]` a nivel de clase. |
| [NeveraController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/NeveraController.cs#L15) | `Edit` (L178/194) y `Delete` (L292/307) **sin comprobar dueño (IDOR)**, más `Index`/`Details` | Poner `[Authorize(Roles = "Administrador")]` en `Index`, `Details`, `Create`, `Edit`, `Delete`. Mantener **abierto a `Usuario,Chef,Administrador`** solo `RecorrerListaCompra` (`NeveraController.Manual.cs:36,50`). |
| [ListaCompraController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/ListaCompraController.cs#L15) | `Edit` (L156/172) y `Delete` (L247/262) **sin comprobar dueño (IDOR)**, más `Index`/`Details` | Poner `[Authorize(Roles = "Administrador")]` a nivel de clase (los usuarios operan siempre en `/IngredienteCompra`). |
| [ComentarioController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/ComentarioController.cs#L15) | `Index`, `Details`, `Create`, `Edit`, `Delete` GET, `RecalcularValoracionMedia` | Poner `[Authorize(Roles = "Administrador")]` en todas esas acciones. Mantener **abiertas a `Usuario,Chef,Administrador`**: `PublicarComentario`, `ToggleMeGusta` y `DeleteConfirmed` POST (que ya valida `CanModify`), arreglando [L297](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/ComentarioController.cs#L297) para redirigir a `Receta/Details` si no es Admin. |
| [ChefController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/ChefController.cs#L16) | `Details`, `Edit`, `PonerPublico`/`PonerPrivado` (vistas crudas duplicadas de `Usuario`) | Poner `[Authorize(Roles = "Administrador")]` a nivel de clase (los Chefs editan su perfil en `/Usuario/Perfil` y `/Usuario/Edit`). |

*(Las rutas de usuario `/IngredienteNevera` y `/IngredienteCompra` ya están protegidas por dueño con `CurrentUserId` y deben seguir accesibles a `Usuario,Chef,Administrador`.)*

---

## 19. Cambiar la forma de ver las descripciones

### Qué ocurre exactamente (causa raíz)
1. **Detalle de receta ([Views/Receta/Details.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Details.cshtml#L51-L54) y [site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L818-L822))**: `.recipe-description` es un `<p>` suelto sin `white-space: pre-line` (se pierden los saltos de línea del `<textarea>` de 2000 caracteres), sin `overflow-wrap: anywhere`, sin enmarcado ni recorte; una descripción larga empuja toda la foto y ficha fuera de pantalla.
2. **Pasos de preparación ([Preparacion.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Preparacion.cshtml#L32) y [site.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/site.css#L1474-L1483))**: falta `overflow-wrap: anywhere` y colores adaptados a modo oscuro.
3. **Resultados de búsqueda ([BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L255) y [recipe-search.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L622-L631))**: falta `overflow-wrap: anywhere` y `line-clamp` estándar.
4. **Editor de pasos ([create-recipe.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/create-recipe.css#L449-L464))**: `white-space: nowrap` corta las descripciones de los pasos en una sola línea.
5. **Tablas Admin ([Views/Receta/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/Index.cshtml#L47) y [Views/Paso/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Paso/Index.cshtml#L36))**: pintan la descripción completa de hasta 2000 caracteres sin límite en `<td>`, rompiendo el ancho de la tabla.

### Cómo solucionarlo
- **En `Receta/Details.cshtml` + `site.css`**: presentar la descripción en un bloque visual diferenciado (tarjeta suave con borde lateral de acento, `white-space: pre-line; overflow-wrap: anywhere; line-height: 1.65;`), truncado inicialmente a 3–4 líneas con un botón **«Ver más / Ver menos»** en JS que solo aparece si el texto desborda (`scrollHeight > clientHeight`).
- **En `Preparacion.cshtml`, `BusquedaAvanzada.cshtml` y `create-recipe.css`**: añadir `overflow-wrap: anywhere;`, cambiar `.create-recipe-step-summary span` a clamp de 2 líneas (`-webkit-line-clamp: 2; white-space: normal;`) y limitar la columna de descripción en las tablas admin con `max-width: 22rem` + clamp de 2 líneas + `title`.

---

## 20. Hacer literalmente toda la página de Admin

### Qué ocurre exactamente (estado actual)
- El panel principal ([_BusinessNavigation.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_BusinessNavigation.cshtml#L1-L175)) es la plantilla por defecto de HARIA en azul `#0d6efd`, con el mismo icono genérico de 4 cuadraditos en las 11 tarjetas, nombres de clase C# sin formatear (`IngredienteCompra`, `LineaReceta`) y textos inútiles (`"1 acceso"`).
- Las ~40 vistas CRUD de las entidades de administración comparten exactamente el mismo HTML Bootstrap genérico (`.card.border-0.shadow-sm`, `thead.table-light`, botones azules), **17 vistas `Details`/`Delete` tienen textos residuales en inglés** (*"Review the complete record information."* / *"This action cannot be undone."*), y [Comentario/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Comentario/Index.cshtml#L12-L19) duplica las alertas `TempData`.

### Cómo solucionarlo (arquitectura escalable sin reescribir 40 vistas a mano)
1. **Base global Bootstrap + CSS dedicado de Backoffice (`wwwroot/css/admin.css`)**:
   - Una vez mapeadas las variables `--bs-*` en `site.css` (**#1**), cargar `admin.css` en `_Layout.cshtml` cuando `User.IsInRole("Administrador")` y estilizar de golpe el patrón estructural común de HARIA (`.edible-admin-shell .card`, `.table`, `dl.row`, botones de acción, formularios y estados vacíos) con estética EDIBLE en claro y oscuro.
2. **Panel de inicio Admin real (`HomeController.cs` + `_BusinessNavigation.cshtml`)**:
   - Cargar en `HomeController.Index()` un `AdminDashboardViewModel` ligero con los conteos reales de cada tabla (`Usuarios`, `Chefs`, `Recetas`, `Ingredientes`, `Comentarios`, etc.).
   - Reemplazar `_BusinessNavigation.cshtml` por un dashboard EDIBLE con barra de KPIs arriba y **3 bloques agrupados** con iconos propios de Bootstrap Icons, nombres en español y accesos directos *«Ver listado»* + *«Crear»*:
     1. *Comunidad y cuentas*: Usuarios, Chefs, Comentarios.
     2. *Recetario y catálogo*: Recetas, Ingredientes, Pasos, Líneas de receta.
     3. *Neveras y compras*: Neveras, Listas de la compra, Alimentos en nevera, Productos de compra (+ Volcado).
3. **Barra superior / subnavegación de administración (`_AdminSubNav.cshtml`)** + **buscador instantáneo de tablas (`wwwroot/js/admin-tables.js`)**:
   - Añadir un breadcrumb / barra rápida de entidades para que el admin navegue entre tablas sin abrir cada vez el desplegable del avatar (y agrupar los enlaces en `_EdibleNavigation.cshtml:92-107`).
   - Un único script de ~40 líneas que inyecte un filtro de búsqueda instantánea y contador de filas visibles sobre cualquier tabla CRUD del backoffice.
4. **Limpieza puntual de vistas**: traducir al español las 17 cabeceras `Details`/`Delete` en inglés, eliminar las alertas duplicadas de `Comentario/Index.cshtml` y añadir el checkbox `EsChef` faltante en `Usuario/Create.cshtml`.

---

## 21. Comprimir más los filtros

### Qué ocurre exactamente (mediciones actuales)
1. **Búsqueda avanzada ([BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L50-L194) y [recipe-search.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L140-L525))**:
   - Incluso en escritorio apila las 5 secciones en **1 sola columna vertical**.
   - Cada `.edible-filter-section` tiene `padding: 1.2rem 0` (~192 px de aire vertical solo entre 5 secciones), cabecera con eyebrow extra «Afina tu búsqueda» (~76 px), `.edible-filter-chips` reserva `margin-top: .65rem` incluso cuando está vacío, y en móvil el drawer fuerza `height: 68dvh`.
2. **Filtros de Nevera ([Views/IngredienteNevera/Index.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/IngredienteNevera/Index.cshtml#L138-L186) y [pantry.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/pantry.css#L258-L361))**:
   - `.pantry-filter-panel` tiene `padding: 20px; margin-bottom: 24px`, gap de `20px`, `min-height: 44px` en selects, píldoras de `40px` y un pie separado con `margin-top: 20px; padding-top: 16px`.

### Cómo solucionarlo
- **En `recipe-search.css` + `BusquedaAvanzada.cshtml`**:
  - En escritorio (`>= 768px`): cambiar `.edible-filter-body` a **grid de 2 columnas** (`grid-template-columns: repeat(2, minmax(0, 1fr)); gap: .75rem 1.15rem; padding: .8rem 1rem;`) con `Tiempo` ocupando todo el ancho (`grid-column: 1 / -1`), reduciendo la altura total del panel en ~55–60 %.
  - En ambos viewports: quitar el eyebrow «Afina tu búsqueda», reducir cabecera a `padding: .55rem 1rem`, labels a `.84rem` (`margin-bottom: .35rem`), añadir `.edible-filter-chips:empty { display: none; }`, compactar inputs a `36px` y en móvil cambiar `height: 68dvh` a `height: auto; max-height: 82dvh` con secciones a `padding: .65rem 0`.
- **En `pantry.css`**: reducir `.pantry-filter-panel` a `padding: 12px 14px; margin-bottom: 16px`, `.pantry-filter-grid` a `gap: 10px 14px`, selects a `36px`, píldoras a `min-height: 34px; padding: 4px 10px; font-size: .8rem` y el footer a `margin-top: 10px; padding-top: 10px` con botones de `34px`.

---

## 22. Poner el título debajo de la etiqueta de «Vegetariana» y puntos suspensivos en títulos largos (solo en móvil)

### Qué ocurre exactamente (causa raíz)
- En [Views/Receta/BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L246-L249), `.edible-diet-badge` ya va antes de `<h3>` en el HTML.
- Pero en [recipe-search.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L564-L595), `.edible-result-title-row` usa `display: flex` en fila horizontal sin override en `@media (max-width: 767.98px)` ([L803-L915](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L803-L915)). Como en móvil la tarjeta usa 3 columnas (`6.1rem 1fr 5rem`), la columna central mide solo ~160 px y la etiqueta «Vegetariana» (~78 px) deja al título apenas ~80 px al lado, sin `min-width: 0` ni `text-overflow: ellipsis`.

### Cómo solucionarlo
1. En [recipe-search.css](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/wwwroot/css/recipe-search.css#L803-L915), dentro de `@media (max-width: 767.98px)` (sin tocar escritorio `min-width: 768px` donde siguen en fila):
   ```css
   .edible-result-title-row {
       flex-direction: column;
       align-items: flex-start;
       gap: .28rem;
   }

   .edible-result-title-row h3 {
       width: 100%;
       min-width: 0;
       max-width: 100%;
       overflow: hidden;
       white-space: nowrap;
       text-overflow: ellipsis;
   }

   .edible-result-title-row h3 a {
       display: block;
       overflow: hidden;
       text-overflow: ellipsis;
   }
   ```
   *(Si preferís permitir 2 líneas antes de los `...`, sustituir `white-space: nowrap` por `display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; white-space: normal;`.)*
2. En [BusquedaAvanzada.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Receta/BusquedaAvanzada.cshtml#L248), añadir `title="@item.Nombre"` al enlace `<a>` para accesibilidad.

---

## 23. Una pestaña de privacidad

### Qué ocurre exactamente (estado actual)
- [HomeController.cs](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Controllers/HomeController.cs#L28) ya tiene `Privacy()`, pero [Views/Home/Privacy.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Home/Privacy.cshtml#L1-L49) es una tarjeta Bootstrap genérica con `alert-info` azul sin estilo EDIBLE ni enlace a los ajustes de privacidad del perfil.
- Solo se enlaza discretamente en el `<footer>` ([_Layout.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_Layout.cshtml#L37)) y no aparece en [_EdibleNavigation.cshtml](file:///c:/Users/legna/Documents/DSM/Edible/generated/Edible.Web/Views/Shared/_EdibleNavigation.cshtml).

### Cómo solucionarlo
1. **Acceso visible sin romper la regla de 5 destinos de la Guía de Estilo**:
   - La barra inferior móvil (`_EdibleNavigation.cshtml:138-183`) ya tiene los 5 destinos principales (`Inicio`, `Buscar`, `Crear receta`, `Nevera`, `Lista`).
   - Añadir una entrada **«Privacidad»** (`bi-shield-lock`, con estado `active` cuando `controller == "Home" && action == "Privacy"`) en el menú `#edibleUserMenu` de `_EdibleNavigation.cshtml` **tanto para usuarios autenticados como anónimos**, mantener/estilizar el enlace persistente en el `<footer>` de `_Layout.cshtml` y enlazarla también desde la pantalla de edición de perfil junto al ajuste de perfil público/privado.
2. **Rediseñar `Views/Home/Privacy.cshtml` con estética EDIBLE (claro y oscuro)**:
   - Sustituir la tarjeta genérica y el `alert-info` azul por un diseño EDIBLE (`.edible-privacy-page` usando `--edible-surface`, `--edible-primary`, `--edible-text`, `--edible-border`), cabecera con icono `bi-shield-check`, aviso académico en paleta EDIBLE y bloques claros con pestañas/anclas rápidas (*Datos*, *Uso*, *Visibilidad*, *Seguridad*, *Tus opciones*) e iconos de Bootstrap Icons.
   - Si el usuario ha iniciado sesión, incluir al pie un botón directo **«Gestionar privacidad de mi perfil»** (`Usuario/Perfil`, donde puede alternar perfil público/privado) + **«Volver al inicio»**.
