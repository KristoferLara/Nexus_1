# NEXUS

NEXUS es un videojuego de ciencia ficción, exploración y supervivencia. El jugador controla a un cadete que explora Génesis, administra recursos y enfrenta anomalías y enemigos vinculados con IRIS.

## Versiones disponibles

La rama principal es `main`. Al clonar el repositorio, la solución C# completa y la documentación están disponibles juntas, sin necesidad de cambiar de rama:

- `Nexus_1.slnx`: solución de Visual Studio con los proyectos de consola y Windows Forms.
- `Nexus_1_WinForms/`: videojuego Windows Forms, con persistencia SQL Server.
- `Nexus_1/`: proyecto de consola.
- `docs/`: documentación de diseño, arquitectura, análisis y evidencias.

La versión actual está identificada con el tag [`v2.0-actual`](https://github.com/KristoferLara/Nexus_1/tree/v2.0-actual). La versión experimental histórica de consola está respaldada en la rama [`archive/consola-v1`](https://github.com/KristoferLara/Nexus_1/tree/archive/consola-v1) y el tag [`v1.0-consola-experimental`](https://github.com/KristoferLara/Nexus_1/tree/v1.0-consola-experimental).

## Requisitos

- Windows para ejecutar Windows Forms.
- SDK de .NET 10.
- Visual Studio compatible con .NET 10 y Windows Forms, o la CLI de .NET.
- SQL Server Express local (` .\\SQLEXPRESS`) para guardar y continuar partidas. Se puede indicar otra instancia con la variable de entorno `NEXUS_SQL_SERVER`.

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

Ambos proyectos están disponibles directamente en `main`. La versión de consola experimental anterior se conserva en `archive/consola-v1` y en el tag `v1.0-consola-experimental`.

## Funcionalidades

La versión Windows Forms incluye selección de cuatro clases (FISICO, ARMAMENTO, MANA y HERRAMIENTAS), exploración de Génesis y la base, combate por turnos, misiones, recompensas, temas visuales y guardado/continuación de partidas con SQL Server. Consulta [DATABASE_ASSESSMENT.md](DATABASE_ASSESSMENT.md) para el alcance de CRUD y las verificaciones de persistencia pendientes.

### Galería visual

Las animaciones GIF mostradas corresponden a la versión de Consola. La versión de Windows Forms renderiza sus gráficos y sprites directamente por código.

<table>
  <tr>
    <td align="center"><img src="docs/assets/readme_github.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github1.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github2.gif" width="240"></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/assets/readme_github3.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github4.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github5.gif" width="240"></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/assets/readme_github6.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github7.gif" width="240"></td>
    <td align="center"><img src="docs/assets/readme_github8.gif" width="240"></td>
  </tr>
</table>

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
