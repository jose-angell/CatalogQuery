# CatalogQuery

## Base de datos local (PostgreSQL)

Requiere Docker Desktop en ejecución. Ejecuta los comandos desde la raíz del repositorio.

### Crear `.env`

Copia `.env.example` a `.env` solo si todavía no tienes uno, porque el comando sobrescribe el archivo:

```sh
cp .env.example .env
```

Cambia los valores antes del primer arranque. `.env` no se versiona.

| Variable            | Uso                                 |
| ------------------- | ----------------------------------- |
| `POSTGRES_DB`       | Base creada en el primer arranque   |
| `POSTGRES_USER`     | Usuario administrador de PostgreSQL |
| `POSTGRES_PASSWORD` | Contraseña de ese usuario           |
| `POSTGRES_PORT`     | Puerto publicado en tu equipo       |

### Arrancar

```sh
docker compose up -d --wait
```

La base queda disponible en `127.0.0.1`, en el puerto `POSTGRES_PORT`, solo desde tu equipo. El contenedor vuelve a arrancar con Docker, salvo que lo hayas detenido.

Para abrir una consola SQL:

```sh
docker compose exec postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
```

### Detener

Los datos se conservan en el volumen `postgres_data`:

```sh
docker compose down
```

### Borrar los datos

> **Atención:** este comando elimina el volumen y todos los datos de la base, sin posibilidad de recuperarlos.

```sh
docker compose down -v
```

### Notas

- `POSTGRES_DB`, `POSTGRES_USER` y `POSTGRES_PASSWORD` solo se aplican al inicializar el volumen. Para cambiarlos después, hazlo dentro de PostgreSQL o borra los datos y vuelve a arrancar.
- Si el puerto está ocupado, cambia `POSTGRES_PORT` en `.env` y vuelve a ejecutar `docker compose up -d --wait`.
- Una variable del sistema con el mismo nombre tiene prioridad sobre `.env`. `docker compose config` muestra los valores efectivos, incluida la contraseña en claro.
