# MISIÓN 02 — Database Assessment

**Fecha:** 30/11/2026  
**Proyecto:** NEXUS_1  
**Rama revisada:** `nexus_ani`

## Alcance de la revisión

Se revisaron el esquema `Nexus_1_WinForms/NEXUS_DB.sql`, la capa de acceso `Nexus_1_WinForms/RepositorioNexus.cs`, los modelos de persistencia, y los flujos de guardar y continuar de `Juego.cs` y `Form1.cs`.

La rama contiene una integración implementada con SQL Server mediante `Microsoft.Data.SqlClient`. El código define operaciones y esquema, pero la revisión del repositorio por sí sola no demuestra que las operaciones se hayan ejecutado correctamente contra una instancia local de SQL Server. Por ello, la validación de ejecución queda separada del análisis estático.

## Tablas identificadas

El script `NEXUS_DB.sql` crea estas 12 tablas:

| Tabla | Propósito |
| --- | --- |
| `ClasesCadete` | Catálogo de clases de personaje. |
| `TiposEnemigo` | Catálogo de tipos de enemigo. |
| `Misiones` | Catálogo común de misiones y recompensas. |
| `Cadetes` | Perfiles de jugadores/cadetes. |
| `Partidas` | Estado principal y progreso de cada partida. |
| `ProgresoMisiones` | Estado de cada misión por partida. |
| `EnemigosPartida` | Enemigos y estado de vida por partida. |
| `Items` | Catálogo de objetos. |
| `Inventario` | Cantidad de objetos de cada partida. |
| `ExploracionCeldas` | Celdas exploradas y recursos recogidos. |
| `HistorialCombates` | Historial y resultados de encuentros. |
| `EventosPartida` | Bitácora de eventos relevantes de cada partida. |

El esquema también crea las vistas `vw_PartidasCadete` y `vw_ProgresoMisiones`; no son tablas base.

## Matriz CRUD

La matriz refleja operaciones que se encuentran en el SQL del repositorio. **Sí (código)** significa que existe una operación correspondiente; no equivale a una prueba de ejecución en una instancia SQL Server. **Pendiente** señala una operación que no se encontró en la capa actual.

| Tabla | Create | Read | Update | Delete |
| --- | --- | --- | --- | --- |
| `ClasesCadete` | Sí (seed) | Sí | No necesario en partida | No necesario |
| `TiposEnemigo` | Sí (seed) | Sí | No necesario en partida | No necesario |
| `Misiones` | Sí (seed) | Sí | No necesario en partida | No necesario |
| `Cadetes` | Sí | Sí | Pendiente | No necesario |
| `Partidas` | Sí | Sí | Sí | Pendiente |
| `ProgresoMisiones` | Sí | Sí | Sí | No necesario |
| `EnemigosPartida` | Sí | Sí | Sí | No necesario |
| `Items` | Sí (seed) | Sí | No necesario en partida | No necesario |
| `Inventario` | Sí | Sí | Sí | No necesario |
| `ExploracionCeldas` | Sí | Sí | Sí | No necesario |
| `HistorialCombates` | Sí | No encontrado en la aplicación | Sí | No necesario |
| `EventosPartida` | Sí | No encontrado en la aplicación | No necesario (bitácora) | No necesario |

Los catálogos se crean y cargan con datos iniciales desde el script idempotente. No se encontró UI ni operación de aplicación para editarlos o eliminarlos. Para tablas de progreso, inventario, enemigos y exploración, se guardan estados mediante actualizaciones y algunas inserciones condicionales. No se encontró una operación `DELETE` explícita para estas entidades.

## Guardar una partida

**Estado del código: implementado. Ejecución con SQL Server: pendiente de verificar.**

- `Form1` crea un `RepositorioNexus` y se lo entrega a `Juego` como `IPersistencia`.
- Al iniciar una partida, `RepositorioNexus.Iniciar()` busca o crea el perfil en `Cadetes`, crea la fila de `Partidas` y crea estados iniciales asociados para misiones y enemigos.
- `Guardar()` actualiza el estado de la partida y persiste misiones, enemigos, celdas exploradas e inventario dentro de una transacción.
- La aplicación guarda en distintos puntos del flujo, como al cambiar a pantallas de menú/base/Genesis y al cerrar (pausando la partida).
- Los parámetros SQL se envían mediante parámetros de comando.

El resultado de `Ejecutar()` es interno y ante un error se registra `UltimoError`; la interfaz no siempre confirma claramente si cada guardado se confirmó o falló. La disponibilidad inicial se comunica, pero no se ha validado aquí con un servidor conectado.

## Continuar una partida

**Estado del flujo: implementado en código. Prueba de extremo a extremo: pendiente.**

- En el menú de título, el jugador elige continuar e introduce su nombre.
- `Form1.AvanzarDesdeRegistro()` llama a `Juego.BuscarPartidaGuardada()`.
- `RepositorioNexus.Buscar()` consulta la partida activa o pausada más recientemente para ese nombre, excluyendo partidas terminadas o con vida cero.
- `LeerPartida()` carga estadísticas, ubicación, inventario, misiones, enemigos sin derrotar y celdas exploradas.
- `Juego.Restaurar()` reconstruye el estado en memoria y `RepositorioNexus.Retomar()` registra el evento de reanudación.

Para comprobar el flujo completo, se debe crear una partida, avanzar y guardar, cerrar la aplicación, volver a iniciarla, elegir continuar con el mismo nombre y verificar que se restauran las estadísticas, misión, ubicación, enemigos y exploración.

## Mejoras pendientes de base de datos

1. **Verificación de ejecución:** probar crear esquema, iniciar partida, guardar, cerrar y continuar con SQL Server Express/local configurado.
2. **Resultado de guardado:** mostrar al jugador un estado claro de guardado correcto o error, aprovechando el resultado de `Ejecutar()` y `UltimoError`.
3. **Pruebas de persistencia:** cubrir insertar/buscar/actualizar/restaurar y errores de conexión o transacción.
4. **Actualización de cadetes:** definir si el nombre/perfil puede editarse y agregar la operación si el juego la necesita.
5. **Retención de partidas:** decidir si las partidas terminadas se conservan indefinidamente o si se requiere archivado/limpieza; actualmente no hay borrado desde la aplicación.
6. **Diagnóstico y despliegue:** documentar configuración del servidor (`NEXUS_SQL_SERVER`), permisos, inicialización del esquema y recuperación ante fallos.

## Referencias

- [NEXUS_DB.sql](Nexus_1_WinForms/NEXUS_DB.sql)
- [RepositorioNexus.cs](Nexus_1_WinForms/RepositorioNexus.cs)
- [Persistencia.cs](Nexus_1_WinForms/Persistencia.cs)
- [Juego.cs](Nexus_1_WinForms/Juego.cs)
- [Form1.cs](Nexus_1_WinForms/Form1.cs)
