# SPEC 01 — PostgreSQL con Docker Compose

> **Estado:** implementado
> **Depende de:** Ninguna
> **Fecha:** 2026-12-31
> **Objetivo:** Levantar una base de datos PostgreSQL local con Docker Compose, configurada desde `.env` y con datos persistentes.

## Alcance

**Incluye:**

- `docker-compose.yml` en la raíz del repositorio, con un único servicio `postgres`.
- `.env` local en la raíz, no versionado.
- `.env.example` en la raíz, versionado y con valores de ejemplo.
- Regla en `.gitignore` para excluir `.env`.
- Volumen con nombre para persistir los datos.
- Healthcheck y política de reinicio.
- Instrucciones de uso en `README.md`.

**Fuera de alcance (para futuras specs):**

- Conexión desde .NET (EF Core, Npgsql, cadena de conexión).
- Esquema, migraciones y datos iniciales.
- Dockerfile y contenedor de la API.
- pgAdmin u otra interfaz de administración.
- Configuración de producción y copias de seguridad.

## Modelo de datos

Esta funcionalidad no introduce estructuras de datos de la aplicación. Introduce estas variables en `.env`:

| Variable            | Uso                                 | Valor en `.env.example` |
| ------------------- | ----------------------------------- | ----------------------- |
| `POSTGRES_DB`       | Base creada en el primer arranque   | `catalogquery`          |
| `POSTGRES_USER`     | Usuario administrador de PostgreSQL | `catalogquery`          |
| `POSTGRES_PASSWORD` | Contraseña de ese usuario           | `change_me`             |
| `POSTGRES_PORT`     | Puerto publicado en el equipo       | `5432`                  |

Configuración del servicio:

| Elemento    | Valor                                                                  |
| ----------- | ---------------------------------------------------------------------- |
| Servicio    | `postgres`                                                             |
| Imagen      | `postgres:18-alpine`                                                   |
| Puerto      | `127.0.0.1:${POSTGRES_PORT}` hacia `5432` del contenedor               |
| Volumen     | `postgres_data` montado en `/var/lib/postgresql`                       |
| Reinicio    | `unless-stopped`                                                       |
| Healthcheck | `pg_isready` por TCP (`-h 127.0.0.1`) con el usuario y base de `.env`  |

Convenciones:

- Las cuatro variables son obligatorias y usan la sintaxis `${VAR:?mensaje}`.
- `docker-compose.yml` no contiene credenciales ni valores por defecto.
- `docker-compose.yml` no usa la clave `version`, obsoleta en Compose v2 y posteriores.

## Plan de implementación

1. Añadir `.env` a `.gitignore`. Prueba: `git check-ignore .env` devuelve `.env`, y `git check-ignore .env.example` no devuelve nada.
2. Crear `.env.example` con las cuatro variables y copiarlo a `.env`, sin sobrescribir un `.env` existente. Prueba: `git status` muestra `.env.example` y no muestra `.env`.
3. Crear `docker-compose.yml` con imagen, variables, puerto y volumen. Prueba: `docker compose config --quiet` termina sin errores y `docker compose up -d` levanta el servicio.
4. Añadir el healthcheck y `restart: unless-stopped`. Prueba: `docker compose up -d --wait` termina con código 0.
5. Documentar en `README.md` cómo crear `.env`, arrancar, detener y borrar los datos. Prueba: los comandos funcionan copiados tal cual.

## Criterios de aceptación

- [x] `docker compose up -d --wait` termina con código 0 y `docker compose ps` muestra `postgres` como `healthy`.
- [x] Una conexión por TCP con el usuario y la contraseña de `.env` ejecuta `SELECT current_database();` y devuelve el valor de `POSTGRES_DB`.
- [x] La misma conexión con una contraseña incorrecta es rechazada.
- [x] `docker compose port postgres 5432` devuelve `127.0.0.1:` seguido del valor de `POSTGRES_PORT`.
- [x] Una tabla de prueba sigue existiendo después de `docker compose down` y `docker compose up -d --wait`.
- [x] Al quitar cualquiera de las cuatro variables de `.env`, `docker compose config` falla y nombra la variable ausente.
- [x] `git check-ignore .env` devuelve `.env`.
- [x] `git ls-files --cached --others --exclude-standard` incluye `.env.example` y no incluye `.env`.
- [x] `docker-compose.yml` no contiene credenciales escritas.
- [x] `README.md` documenta la creación de `.env`, el arranque, la detención y el borrado de datos.

La prueba de contraseña debe conectar con `-h postgres` desde el contenedor, o desde el equipo. La imagen no pide contraseña en conexiones por socket ni por `127.0.0.1` dentro del contenedor.

## Decisiones

- **Sí:** `postgres:18-alpine`. Es una versión reciente y ligera, y no hay datos que migrar.
- **No:** `postgres:17-alpine`. No hay ninguna dependencia que obligue a usar la versión anterior.
- **No:** `postgres:18` (Debian). Es más pesada y no se necesita soporte avanzado de collations.
- **Sí:** volumen con nombre. Docker gestiona los permisos y los datos quedan fuera del repositorio.
- **No:** carpeta local para los datos. El repositorio está en OneDrive y la sincronización puede corromper la base.
- **No:** scripts en `/docker-entrypoint-initdb.d`. El esquema se definirá en otra spec.
- **Sí:** `.env` ignorado y `.env.example` versionado. Protege las credenciales y documenta las variables.
- **Sí:** fallar si falta una variable. Evita arrancar con credenciales inesperadas.
- **No:** valores por defecto en el compose. Duplicarían la configuración de `.env`.
- **Sí:** publicar solo en `127.0.0.1`. La API local puede conectarse sin exponer la base a la red.
- **Sí:** healthcheck por TCP. El servidor temporal de inicialización solo escucha por socket y daría un falso `healthy`.
- **Sí:** `restart: unless-stopped`. La base vuelve al iniciar Docker, salvo que se haya detenido a propósito.
- **No:** pgAdmin ni la API en el compose. Amplían el alcance y van en otras specs.

## Riesgos

| Riesgo | Mitigación |
| ------ | ---------- |
| Cambiar base, usuario o contraseña en `.env` no afecta a un volumen ya inicializado. | Documentar en `README.md` que hay que cambiarlo en PostgreSQL o recrear el volumen. |
| `docker compose down -v` borra todos los datos. | Advertirlo en `README.md` junto al comando. |
| `POSTGRES_PORT` ya está ocupado en el equipo. | Cambiar el valor en `.env` y recrear el contenedor. |
| Montar el volumen en `/var/lib/postgresql/data`, la ruta usada hasta la 17, impide el arranque o la persistencia correcta en la 18. | Usar `/var/lib/postgresql`. |
| Una variable del sistema con el mismo nombre tiene prioridad sobre `.env`. | Comprobar los valores efectivos con `docker compose config`, que muestra la contraseña en claro. |

## Lo que **no** está en esta spec

- Conexión desde .NET.
- Esquema, migraciones y datos iniciales.
- API en Docker.
- pgAdmin.
- Producción y copias de seguridad.

Cada uno de estos puntos, si llega, va en su propia spec.
