# SPEC 03 — Entidades Category y Product

> **Estado:** aprobado
> **Depende de:** SPEC 02
> **Fecha:** 2027-01-01
> **Objetivo:** Crear las entidades de dominio `Category` y `Product`, con sus validaciones y su relación de muchos a muchos.

## Alcance

**Incluye:**

- Clase `Category` en `CatalogQuery/Domain/Category.cs`.
- Clase `Product` en `CatalogQuery/Domain/Product.cs`.
- Clase interna `NameNormalizer` en `CatalogQuery/Domain/NameNormalizer.cs`, usada por las tres entidades.
- Cambio interno en `Brand.cs` para usar `NameNormalizer`, sin modificar su comportamiento.
- Pruebas de ambas entidades en `CatalogQuery.Tests/Domain`.
- Actualización de `CLAUDE.md` con las nuevas entidades y la regla de visibilidad.

**Fuera de alcance (para futuras specs):**

- Persistencia: EF Core, tablas, tabla intermedia, índices únicos y migraciones.
- Endpoints de productos y categorías.
- Consultas del catálogo público y vista de administradores.
- Movimientos de inventario (entradas, salidas y reservas).
- Varias monedas, impuestos y descuentos.
- Jerarquía de categorías.
- Autenticación y autorización.

## Modelo de datos

Ambas clases van en el espacio de nombres `CatalogQuery.Domain`.

### Category

| Propiedad   | Tipo        | Reglas                                                                          |
| ----------- | ----------- | ------------------------------------------------------------------------------- |
| `Id`        | `Guid`      | Se genera con `Guid.CreateVersion7()` al crear la categoría.                    |
| `Name`      | `string`    | Obligatorio, normalizado como `Brand.Name`, máximo 200 caracteres. Único (ver Reglas de negocio). |
| `IsActive`  | `bool`      | `true` al crear la categoría.                                                   |
| `CreatedAt` | `DateTime`  | UTC. No cambia después de crear la categoría.                                   |
| `UpdatedAt` | `DateTime?` | UTC. `null` hasta el primer cambio real.                                        |

```csharp
public Category(string name, TimeProvider timeProvider);
public void Rename(string name, TimeProvider timeProvider);
public void Activate(TimeProvider timeProvider);
public void Deactivate(TimeProvider timeProvider);
```

### Product

| Propiedad     | Tipo                            | Reglas                                                                      |
| ------------- | ------------------------------- | --------------------------------------------------------------------------- |
| `Id`          | `Guid`                          | Se genera con `Guid.CreateVersion7()` al crear el producto.                 |
| `SKU`         | `string`                        | Obligatorio, en mayúsculas, sin espacios, máximo 50 caracteres. Único (ver Reglas de negocio). |
| `Name`        | `string`                        | Obligatorio, máximo 500 caracteres. Conserva mayúsculas y minúsculas.       |
| `BrandId`     | `Guid`                          | Obligatorio, distinto de `Guid.Empty`. Relación N:1 con `Brand`.            |
| `Price`       | `decimal`                       | Mayor que 0, hasta 2 decimales, máximo `9999999999999999.99`.               |
| `Stock`       | `int`                           | Mayor o igual a 0.                                                          |
| `IsActive`    | `bool`                          | `true` al crear el producto.                                                |
| `Categories`  | `IReadOnlyCollection<Category>` | Relación N:M. Siempre contiene al menos una categoría, sin repetidas.       |
| `IsAvailable` | `bool`                          | Calculado: `Stock > 0`. No tiene `set` y no depende de `IsActive`.          |
| `CreatedAt`   | `DateTime`                      | UTC. No cambia después de crear el producto.                                |
| `UpdatedAt`   | `DateTime?`                     | UTC. `null` hasta el primer cambio real.                                    |

```csharp
public Product(
    string sku,
    string name,
    Guid brandId,
    decimal price,
    int stock,
    IEnumerable<Category> categories,
    TimeProvider timeProvider);

public void ChangeSku(string sku, TimeProvider timeProvider);
public void Rename(string name, TimeProvider timeProvider);
public void ChangeBrand(Guid brandId, TimeProvider timeProvider);
public void ChangePrice(decimal price, TimeProvider timeProvider);
public void SetStock(int stock, TimeProvider timeProvider);
public void AddCategory(Category category, TimeProvider timeProvider);
public void RemoveCategory(Category category, TimeProvider timeProvider);
public void Activate(TimeProvider timeProvider);
public void Deactivate(TimeProvider timeProvider);
```

### Convenciones

- Se mantienen las de la SPEC 02: `private set`, constructor privado sin parámetros, `TimeProvider` y fechas UTC.
- Una operación que no cambia ningún valor no falla y no modifica `UpdatedAt`.
- Una operación rechazada no modifica ninguna propiedad.
- Las longitudes se validan después de normalizar.
- `SKU` se recorta por los extremos y pasa a mayúsculas con `ToUpperInvariant()`. Un espacio interno se rechaza.
- Ejemplo: `" abc-01 "` se guarda como `"ABC-01"`, y `"abc 01"` se rechaza.
- `Product.Name` se recorta y colapsa los espacios internos. Ejemplo: `"  iPhone   15 "` se guarda como `"iPhone 15"`.
- Los decimales del precio se evalúan por valor: `10.500` se acepta y `10.505` se rechaza. Nunca se redondea.
- Las categorías se comparan por `Id`. Las repetidas del constructor se guardan una sola vez.
- Añadir una categoría ya asignada, o quitar una no asignada, no cambia nada.
- Los datos inválidos lanzan `ArgumentException` o una clase derivada.
- Quitar la última categoría lanza `InvalidOperationException`.

### Reglas de negocio

- **Unicidad.** No puede haber dos productos con el mismo `SKU` ni dos categorías con el mismo `Name`, ya normalizados. La spec de persistencia lo garantizará con índices únicos.
- **Visibilidad de un producto.** El catálogo público muestra un producto solo si se cumplen las tres condiciones: está activo, su marca está activa y tiene al menos una categoría activa.
- **Categoría inactiva.** Se oculta del catálogo público, también dentro de los productos que siguen visibles.
- **Administradores.** Ven todos los productos y categorías, activos o no.
- **Cómo se aplicará.** Desactivar una categoría no modifica sus productos. Las consultas futuras deberán aplicar estos filtros.
- **Asignación de inactivas.** Un producto puede crearse con una marca o categoría inactiva, o asignarse a ella.
- **Existencia de la marca.** `Product` solo conoce `BrandId` y no comprueba que la marca exista. Lo garantizará la clave foránea.

## Plan de implementación

1. Crear `NameNormalizer` con la lógica de recorte, colapso de espacios y longitud máxima que hoy está en `Brand.NormalizeName`, con las mayúsculas como opción. Usarla desde `Brand`. Prueba: `BrandTests` pasa sin modificar sus pruebas.
2. Crear `Category` completa, con `CategoryTests.cs`. Prueba: todas las pruebas pasan.
3. Crear `Product` con sus propiedades, el constructor y sus validaciones, con las pruebas de creación en `ProductTests.cs`. Prueba: todas las pruebas pasan.
4. Añadir `ChangeSku`, `Rename` y `ChangeBrand` con sus pruebas. Prueba: todas las pruebas pasan.
5. Añadir `ChangePrice` y `SetStock` con sus pruebas. Prueba: todas las pruebas pasan.
6. Añadir `AddCategory` y `RemoveCategory` con sus pruebas. Prueba: todas las pruebas pasan.
7. Añadir `Activate` y `Deactivate` de `Product` con sus pruebas. Prueba: todas las pruebas pasan.
8. Actualizar `CLAUDE.md` con las entidades, sus convenciones y la regla de visibilidad. Prueba: `CLAUDE.md` ya no dice que `Brand` es la única entidad.

## Criterios de aceptación

**Generales**

- [x] `dotnet build CatalogQuery.slnx` termina sin errores ni advertencias nuevas.
- [x] `dotnet test CatalogQuery.slnx` pasa y cubre cada criterio de comportamiento de esta lista.
- [x] Las pruebas existentes de `BrandTests.cs` pasan sin modificarse.
- [x] Ninguna propiedad de `Category` ni de `Product` tiene un `set` público.
- [x] `CatalogQuery.csproj` no incorpora paquetes nuevos.
- [x] `CLAUDE.md` documenta ambas entidades y las tres condiciones de visibilidad de un producto.

**Comunes a Category y Product**

- [x] Una entidad nueva tiene `Id` de versión 7, `IsActive` en `true` y `UpdatedAt` en `null`.
- [x] `CreatedAt` coincide con la hora del `TimeProvider` y su `Kind` es `Utc`.
- [x] Cada operación que cambia un valor asigna `UpdatedAt` en UTC.
- [x] Repetir una operación con el mismo valor normalizado no cambia `UpdatedAt`.
- [x] Una operación rechazada no modifica ninguna propiedad, incluida `UpdatedAt`.
- [x] `Id` y `CreatedAt` no cambian con ninguna operación.
- [x] Un nombre nulo, vacío o solo con espacios lanza `ArgumentException` o una derivada, al crear y al renombrar.

**Category**

- [x] `"  Ropa   deportiva "` se guarda como `"ROPA DEPORTIVA"`, al crear y al renombrar.
- [x] Un nombre normalizado de 200 caracteres se acepta y uno de 201 se rechaza.

**Product**

- [x] `" abc-01 "` se guarda como `"ABC-01"`, al crear y con `ChangeSku`.
- [x] Un `SKU` nulo, vacío, con espacios internos o de 51 caracteres se rechaza, y uno de 50 se acepta.
- [x] `"  iPhone   15 "` se guarda como `"iPhone 15"`, al crear y al renombrar.
- [x] Un nombre normalizado de 500 caracteres se acepta y uno de 501 se rechaza.
- [x] `Guid.Empty` como `BrandId` se rechaza, al crear y con `ChangeBrand`.
- [x] Los precios `0.01`, `10.500` y `9999999999999999.99` se aceptan.
- [x] Los precios `0`, `-1`, `10.505` y `10000000000000000` se rechazan.
- [x] Un `Stock` de `0` se acepta y uno de `-1` se rechaza, al crear y con `SetStock`.
- [x] `IsAvailable` es `false` con `Stock` en `0` y `true` con `Stock` en `1`, también si el producto está inactivo.
- [x] Crear un producto con una lista de categorías nula, vacía o con un elemento nulo se rechaza.
- [x] Crear un producto con la misma categoría dos veces la guarda una sola vez.
- [x] Un producto admite varias categorías, y una misma categoría puede estar en varios productos.
- [x] `AddCategory` y `RemoveCategory` rechazan una categoría nula.
- [x] Añadir una categoría asignada o quitar una no asignada no cambia `Categories` ni `UpdatedAt`.
- [x] Quitar la última categoría lanza `InvalidOperationException` y el producto la conserva.
- [x] `Categories` no se puede modificar desde fuera, ni siquiera convirtiéndola a `ICollection<Category>`.
- [x] Un producto se puede crear con una categoría inactiva, y también se le puede añadir después.

## Decisiones

- **Sí:** las dos entidades en una spec. `Product` exige al menos una `Category`, así que no se puede crear sin ella.
- **No:** incluir persistencia o endpoints. Cada uno va en su propia spec.
- **Sí:** `SKU` de 50 caracteres. Cubre los códigos habituales y mantiene pequeño el índice único.
- **No:** `SKU` de 200 caracteres. No hay códigos externos que lo justifiquen.
- **No:** limitar los caracteres del `SKU`. Podría rechazar códigos válidos de proveedores.
- **Sí:** permitir cambiar el `SKU`. Un error se corrige sin recrear el producto. La referencia estable es `Id`.
- **Sí:** `Category.Name` en mayúsculas. Evita duplicados con un índice único simple, igual que en `Brand`.
- **No:** `Product.Name` en mayúsculas. Es un texto para mostrar y no necesita ser único.
- **Sí:** precio mayor que 0. Evita publicar productos gratis por error.
- **Sí:** 2 decimales y rechazar los demás. Redondear ocultaría errores en los datos de entrada.
- **Sí:** precio máximo de `9999999999999999.99`. Es el límite de `numeric(18,2)` y evita un error tardío al guardar.
- **Sí:** una sola moneda implícita. Varias monedas van en otra spec.
- **Sí:** al menos una categoría por producto. Todo producto queda clasificado.
- **Sí:** `IReadOnlyCollection<Category>` para `Categories`. Obliga a usar los métodos que protegen el mínimo de una categoría.
- **No:** `ICollection<Category>`, el tipo propuesto al inicio. Permitiría vaciar la lista desde fuera.
- **Sí:** `AddCategory` y `RemoveCategory`. Expresan cada cambio por separado.
- **No:** reemplazar la lista completa. Se puede añadir si un endpoint lo necesita.
- **Sí:** `SetStock` con valor absoluto. Es suficiente para un catálogo.
- **No:** sumar y restar stock. Pertenece a una spec de inventario.
- **Sí:** mostrar un producto mientras tenga una categoría activa. Ocultar una categoría no debe retirar productos que siguen clasificados en otra.
- **No:** ocultar el producto por una sola categoría inactiva. Sería excesivo en una relación N:M.
- **Sí:** permitir marcas y categorías inactivas. Ayuda a preparar productos antes de publicarlos.
- **No:** propiedades `Product.Brand` y `Category.Products`. Se añadirán si una consulta las necesita.
- **Sí:** extraer `NameNormalizer`. Tres entidades comparten la regla y copiarla permitiría que se separen.

## Riesgos

| Riesgo | Mitigación |
| ------ | ---------- |
| La unicidad de `SKU` y `Category.Name` no está garantizada hasta que exista la persistencia. | La spec de persistencia debe incluir ambos índices únicos. |
| Una consulta del catálogo olvida alguna de las tres condiciones de visibilidad. | La spec del catálogo debe incluirlas en sus criterios de aceptación. |
| Un producto con una sola categoría desaparece del catálogo al desactivarla. | Es el comportamiento elegido. La spec de administración puede avisar antes de desactivar. |
| `AddCategory` o `RemoveCategory` sobre un producto leído sin sus categorías daría resultados incorrectos. | La spec de persistencia debe cargar `Categories` siempre que se modifique un producto. |
| Extraer la normalización cambia `Brand` sin querer. | Las pruebas de `BrandTests.cs` deben pasar sin modificarse. |
| Cambiar el `SKU` rompe referencias en sistemas externos. | Las integraciones deben usar `Id` como referencia. |

## Lo que **no** está en esta spec

- Persistencia, índices únicos y migraciones.
- Endpoints de productos y categorías.
- Catálogo público y vista de administradores.
- Movimientos de inventario.
- Varias monedas, impuestos y descuentos.
- Jerarquía de categorías.
- Autenticación y autorización.

Cada uno de estos puntos, si llega, va en su propia spec.
