# NEXUS

NEXUS es un videojuego de ciencia ficción, exploración y supervivencia. El jugador controla a un cadete que explora Génesis, administra recursos y enfrenta anomalías y enemigos vinculados con IRIS.

## Estructura y versiones

La rama principal es `main`. Después de clonar el repositorio encontrarás en esa rama la solución C# completa y la documentación:

- `Nexus_1.slnx`: solución de Visual Studio con los proyectos de consola y Windows Forms.
- `Nexus_1_WinForms/`: videojuego Windows Forms, con persistencia SQL Server.
- `Nexus_1/`: proyecto histórico de consola.
- `docs/`: documentación de diseño, arquitectura, análisis y evidencias.
- `DATABASE_ASSESSMENT.md`, `ENGINEERING_REVIEW.md` e `INFRASTRUCTURE_REQUEST.md`: evaluaciones técnicas y solicitud de infraestructura.

La versión actual está identificada con el tag [`v2.0-actual`](https://github.com/KristoferLara/Nexus_1/releases/tag/v2.0-actual). La versión experimental histórica de consola está respaldada en la rama [`archive/consola-v1`](https://github.com/KristoferLara/Nexus_1/tree/archive/consola-v1) y el tag [`v1.0-consola-experimental`](https://github.com/KristoferLara/Nexus_1/releases/tag/v1.0-consola-experimental).

## Requisitos

- Windows para ejecutar Windows Forms.
- SDK de .NET 10.
- Visual Studio compatible con .NET 10 y Windows Forms, o la CLI de .NET.
- SQL Server Express local (`.SQLEXPRESS`) para guardar y continuar partidas. Se puede indicar otra instancia con la variable de entorno `NEXUS_SQL_SERVER`.

## Ejecutar Windows Forms

Desde la raíz del repositorio clonado en `main`:

```bash
dotnet run --project Nexus_1_WinForms/Nexus_1_WinForms.csproj
```

También puedes abrir `Nexus_1.slnx` en Visual Studio y seleccionar `Nexus_1_WinForms` como proyecto de inicio. Al iniciar, la aplicación comprueba la disponibilidad de SQL Server e inicializa el esquema si hace falta. Si la base de datos no está disponible, se puede jugar, pero el progreso no se guardará.

## Ejecutar la versión actual de consola

Desde la raíz del repositorio:

```bash
dotnet run --project "Nexus_1/Nexus_1.csproj"
```

La rama `main` contiene ambos proyectos. La versión de consola experimental anterior se conserva en `archive/consola-v1` y en el tag `v1.0-consola-experimental`.

## Funcionalidades

La versión Windows Forms incluye selección de cuatro clases (FISICO, ARMAMENTO, MANA y HERRAMIENTAS), exploración de Génesis y la base, combate por turnos, misiones, recompensas, temas visuales y guardado/continuación de partidas con SQL Server. Consulta [DATABASE_ASSESSMENT.md](DATABASE_ASSESSMENT.md) para el alcance de CRUD y las verificaciones de persistencia pendientes.

## Documentación

- [Estructura de Windows Forms](docs/estructura-winforms.md)
- [Diseño del juego](docs/diseno-del-juego.md)
- [Arquitectura actual](docs/arquitectura-actual.md)
- [Arquitectura propuesta](docs/arquitectura-propuesta.md)
- [Modelo de datos propuesto para SQL Server](docs/modelo-de-datos-propuesto.md)
- [Análisis técnico](docs/analisis-tecnico.md)
- [Evidencias, bocetos y diagramas](docs/evidencias/)
- [Evaluación de base de datos](DATABASE_ASSESSMENT.md)
- [Engineering Review](ENGINEERING_REVIEW.md)
- [Solicitud de infraestructura](INFRASTRUCTURE_REQUEST.md)

Las evaluaciones distinguen las funciones implementadas en el código de las que todavía requieren verificación de ejecución.
