# SPEC 02 — Entidad Brand

> **Estado:** implementado
> **Depende de:** Ninguna
> **Fecha:** 2027-01-01
> **Objetivo:** Crear la entidad de dominio `Brand`, con nombre normalizado, estado activo y fechas en UTC.

## Alcance

**Incluye:**

- Clase `Brand` en `CatalogQuery/Domain/Brand.cs`.
- Normalización y validación de `Name`.
- Operaciones para renombrar, activar y desactivar.
- Proyecto de pruebas `CatalogQuery.Tests` con xUnit, añadido a `CatalogQuery.slnx`.
- Actualización de `CLAUDE.md` con la carpeta `Domain` y el proyecto de pruebas.

**Fuera de alcance (para futuras specs):**

- Persistencia: EF Core, tabla, clave primaria, índice único y migraciones.
- Endpoints de marcas.
- Entidad `Product` y su relación con `Brand`.
- Catálogo público y vista de administradores.
- Autenticación y autorización.

## Modelo de datos

Clase `Brand`, en el espacio de nombres `CatalogQuery.Domain`:

| Propiedad   | Tipo        | Reglas                                                                          |
| ----------- | ----------- | ------------------------------------------------------------------------------- |
| `Id`        | `Guid`      | Identificador. Se genera con `Guid.CreateVersion7()` al crear la marca.         |
| `Name`      | `string`    | Obligatorio, normalizado, máximo 200 caracteres. Único (ver Reglas de negocio). |
| `IsActive`  | `bool`      | `true` al crear la marca.                                                       |
| `CreatedAt` | `DateTime`  | UTC. No cambia después de crear la marca.                                       |
| `UpdatedAt` | `DateTime?` | UTC. `null` hasta el primer cambio real.                                        |

Operaciones públicas:

```csharp
public Brand(string name, TimeProvider timeProvider);
public void Rename(string name, TimeProvider timeProvider);
public void Activate(TimeProvider timeProvider);
public void Deactivate(TimeProvider timeProvider);
```

Convenciones:

- Ninguna propiedad se puede modificar desde fuera de la clase.
- `Name` se normaliza en este orden: recortar extremos, colapsar espacios internos en uno solo y pasar a mayúsculas con `ToUpperInvariant()`.
- Ejemplo: `"  Coca   Cola "` se guarda como `"COCA COLA"`.
- Los acentos se conservan: `NESTLÉ` y `NESTLE` son nombres distintos.
- La longitud se valida después de normalizar.
- Un nombre nulo, vacío, solo con espacios o de más de 200 caracteres lanza `ArgumentException` o una clase derivada.
- Si una operación no cambia ningún valor, no falla y no modifica `UpdatedAt`.

### Reglas de negocio

- **Unicidad.** No puede haber dos marcas con el mismo `Name` normalizado. La entidad no conoce a las demás marcas, así que la spec de persistencia lo garantizará con un índice único.
- **Marca inactiva.** La marca y todos sus productos se ocultan del catálogo público. Los administradores siguen viendo ambos.
- **Cómo se aplicará.** `Deactivate` solo cambia la marca. Las consultas del catálogo público deberán exigir que la marca esté activa, sin modificar los productos.

## Plan de implementación

1. Crear `CatalogQuery.Tests` con `dotnet new xunit --framework net10.0`, referenciar `CatalogQuery` y añadirlo a `CatalogQuery.slnx`. Borrar la prueba de ejemplo. Prueba: `dotnet build CatalogQuery.slnx` termina sin errores.
2. Crear `CatalogQuery/Domain/Brand.cs` con las propiedades, el constructor y la normalización de `Name`. Añadir `CatalogQuery.Tests/Domain/BrandTests.cs` con las pruebas de creación. Prueba: `dotnet test --solution CatalogQuery.slnx` o `dotnet test CatalogQuery.slnx`, según el ejecutor de la plantilla, termina en verde.
3. Añadir `Rename` con sus pruebas. Prueba: todas las pruebas pasan.
4. Añadir `Activate` y `Deactivate` con sus pruebas. Prueba: todas las pruebas pasan.
5. Actualizar `CLAUDE.md`: comando de pruebas, carpeta `Domain` y convenciones de la entidad. Prueba: el comando documentado funciona copiado tal cual.

## Criterios de aceptación

- [x] `dotnet build CatalogQuery.slnx` termina sin errores ni advertencias nuevas.
- [x] Las pruebas de la solución pasan y cubren cada criterio de comportamiento de esta lista.
- [x] `Brand` está en `CatalogQuery/Domain/Brand.cs` y ninguna propiedad tiene un `set` público.
- [x] Una marca nueva tiene `Id` distinto de `Guid.Empty` y de versión 7, `IsActive` en `true` y `UpdatedAt` en `null`.
- [x] `CreatedAt` coincide con la hora del `TimeProvider` y su `Kind` es `Utc`.
- [x] `"  Coca   Cola "` se guarda como `"COCA COLA"`, tanto al crear como al renombrar.
- [x] `"Nestlé"` se guarda como `"NESTLÉ"`.
- [x] Un nombre nulo, vacío o solo con espacios lanza `ArgumentException` o una derivada, al crear y al renombrar.
- [x] Un nombre normalizado de 200 caracteres se acepta y uno de 201 se rechaza.
- [x] Un `Rename` rechazado no modifica `Name` ni `UpdatedAt`.
- [x] `Deactivate` sobre una marca activa deja `IsActive` en `false` y asigna `UpdatedAt` en UTC.
- [x] `Activate` sobre una marca inactiva deja `IsActive` en `true` y asigna `UpdatedAt` en UTC.
- [x] Repetir `Activate`, `Deactivate` o `Rename` con el mismo valor normalizado no cambia `UpdatedAt`.
- [x] `Id` y `CreatedAt` no cambian con ninguna operación.
- [x] `CatalogQuery.csproj` no incorpora paquetes nuevos.
- [x] `CLAUDE.md` documenta la carpeta `Domain` y cómo ejecutar las pruebas.

## Decisiones

- **Sí:** limitar la spec a la entidad. Mantiene el cambio pequeño y verificable.
- **No:** incluir persistencia o endpoints. Cada uno va en su propia spec.
- **Sí:** guardar `Name` en mayúsculas. Un índice único simple bastará para ignorar mayúsculas y minúsculas.
- **No:** conservar la escritura original. Se acepta que `iPhone` se muestre como `IPHONE`.
- **Sí:** recortar y colapsar espacios. Evita duplicados que solo difieren en espacios.
- **No:** ignorar acentos. Distinguen nombres reales.
- **Sí:** máximo de 200 caracteres. Da margen a nombres comerciales largos.
- **Sí:** `Guid` v7 generado en la entidad. Es ordenable por tiempo y el `Id` existe antes de guardar.
- **No:** `Guid` v4 ni `Id` generado por la base. El primero fragmenta más el índice y el segundo depende de la persistencia.
- **Sí:** `UpdatedAt` cambia solo con cambios reales. Refleja la última modificación efectiva.
- **Sí:** recibir `TimeProvider`. Permite probar las fechas y viene incluido en .NET.
- **Sí:** `ArgumentException` para nombres inválidos. Es la convención de .NET y no exige tipos propios.
- **Sí:** filtrar por el estado de la marca en las consultas futuras. Al reactivarla, cada producto conserva su propio estado.
- **No:** desactivar los productos en cascada. Se perdería qué productos ya estaban inactivos.
- **Sí:** proyecto xUnit. Sin API ni base de datos, es la forma repetible de comprobar las reglas.
- **Sí:** constructor privado sin parámetros y `private set` en todas las propiedades. Prepara la clase para EF Core sin permitir cambios desde fuera. El mapeo se comprobará en la spec de persistencia.

## Riesgos

| Riesgo | Mitigación |
| ------ | ---------- |
| La unicidad no está garantizada hasta que exista la persistencia. | La spec de persistencia debe incluir el índice único sobre `Name`. |
| Una consulta futura del catálogo olvida filtrar por marca activa. | Las specs de `Product` y del catálogo deben incluir esta regla en sus criterios de aceptación. |
| El mismo acento puede codificarse de dos formas en Unicode y producir nombres distintos que se ven iguales. | Se acepta en esta spec. La spec de persistencia debe decidirlo antes de crear el índice único. |

## Lo que **no** está en esta spec

- Persistencia, índice único y migraciones.
- Endpoints de marcas.
- `Product` y su relación con `Brand`.
- Catálogo público y vista de administradores.
- Autenticación y autorización.

Cada uno de estos puntos, si llega, va en su propia spec.
