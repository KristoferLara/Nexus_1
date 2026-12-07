# Jornada 01 — Engineering Review

**Fecha:** 30/11/2026  
**Modalidad:** Presencial  
**Proyecto:** NEXUS_1  
**Rama revisada:** `nexus_ani`

## Misión 01 — Technical Assessment

Esta revisión identifica ejemplos de lógica, colecciones, programación orientada a objetos, Windows Forms y persistencia. Los fragmentos corresponden a la rama indicada. La integración concreta con SQL Server queda registrada como mejora pendiente.

### 1. Lógica de programación: selección de clase

**Ubicación:** `Nexus_1_WinForms/Juego.cs`, método `IniciarPartida()`.

```csharp
if (SeleccionClase <= 0 || SeleccionClase > Clases.Length)
    indiceReal = Random.Shared.Next(Clases.Length);
else
    indiceReal = SeleccionClase - 1;

TipoPersonaje = Clases[indiceReal];
Cadete = new Cadete(nombreEntrada.Trim());
TieneArma = TipoPersonaje == "ARMAMENTO";
```

El código decide si el jugador eligió una clase específica o la opción aleatoria y prepara el personaje de acuerdo con esa selección. Es importante porque define la clase y el equipo iniciales de la partida.

### 2. Arreglos y colecciones: lista de misiones

**Ubicación:** `Nexus_1_WinForms/Juego.cs`, método `PrepararMundo()`.

```csharp
misiones.Clear();
misiones.Add(new Mision(
    "EL PRIMER OBJETIVO",
    "Derrota al enemigo LIQUIDO (6,5).",
    "LIQUIDO",
    "Este enemigo reduce el daño de tus ataques.",
    20, 50));
```

`misiones` es una lista que se limpia y recibe las misiones de la partida. El juego la consulta para mostrar objetivos y revisar el avance del jugador.

### 3. Programación orientada a objetos: combate

**Ubicación:** `Nexus_1_WinForms/Modelos.cs`, clase `Combate`, método `Atacar()`.

```csharp
public bool Atacar(out int aplicado, bool otorgarPoder)
{
    int d = DanioJugador;
    if (efectosActivos && Enemigo.Efecto == "LIQUIDO")
        d = (int)(d * 0.70);

    aplicado = d;
    Enemigo.RecibirDanio(d);

    if (!Enemigo.Derrotado) return false;
    if (otorgarPoder) Jugador.GanarPoder(PoderPorEnemigo);
    return true;
}
```

`Combate` encapsula las reglas de ataque e interactúa con los objetos `Enemigo` y `Cadete`. Así se actualizan la vida y las recompensas según las reglas del juego.

### 4. Windows Forms: formulario y eventos de teclado

**Ubicación:** `Nexus_1_WinForms/Form1.cs`, método `Form1_KeyDown()`.

```csharp
void Form1_KeyDown(object sender, KeyEventArgs e)
{
    teclasPulsadas.Add(e.KeyCode);
    Keys k = e.KeyCode;

    if (juego.Dialogo != null)
    {
        if (k == Keys.E || k == Keys.Enter)
            juego.ResolverDialogo(true);
        else if (k == Keys.X || k == Keys.Escape)
            juego.ResolverDialogo(false);

        Refrescar();
        return;
    }

    switch (pantalla)
    {
        case Pantalla.Genesis:
            TeclaGenesis(k);
            break;
        case Pantalla.Combate:
            TeclaCombate(k);
            break;
    }
}
```

El evento recibe las teclas y responde según la pantalla activa, como el mapa o el combate. Esto conecta las acciones del jugador con las reglas del videojuego.

### 5. Integración de C# con SQL Server

**Estado:** **Mejora pendiente.**

En el código revisado, `Form1` utiliza `RepositorioNexus` para inicializar y consultar la disponibilidad de persistencia, mientras que `Juego` delega las operaciones mediante `IPersistencia`. También existe `SinPersistencia`, cuya implementación no guarda datos. No se encontró una implementación concreta que conecte con SQL Server; la documentación del repositorio indica que `Microsoft.Data.SqlClient` aún no está añadido ni probado.

La persistencia con SQL Server permitiría guardar y recuperar partidas y su progreso entre sesiones.

## Referencias

- [Juego.cs](Nexus_1_WinForms/Juego.cs)
- [Modelos.cs](Nexus_1_WinForms/Modelos.cs)
- [Form1.cs](Nexus_1_WinForms/Form1.cs)
- [Persistencia.cs](Nexus_1_WinForms/Persistencia.cs)
- [Modelo de datos propuesto](docs/modelo-de-datos-propuesto.md)
