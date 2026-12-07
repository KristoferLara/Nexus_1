# MISIÓN 03 — Infrastructure Request

**Fecha:** 30/11/2026  
**Proyecto base:** NEXUS_1  
**Rama revisada:** `nexus_ani`  
**Estado:** Solicitud preliminar sujeta a revisión y autorización docente

> Los recursos propuestos son estimaciones para una prueba académica pequeña. La asignación final debe ajustarse a las plantillas, versiones y políticas disponibles en Proxmox.

## Solicitud A — NEXUS

### Componentes que se instalarían

- Microsoft SQL Server para alojar `NEXUS_DB`.
- Esquema y catálogos del proyecto desde `Nexus_1_WinForms/NEXUS_DB.sql`.
- Opcional: una carpeta de distribución de la aplicación para que los clientes descarguen el ejecutable.

**Importante:** la versión actual es un cliente Windows Forms, no un servicio web. No hace falta instalar el videojuego como servidor; el ejecutable se instala en los equipos Windows de los usuarios. Para que los clientes se conecten de forma segura sin exponer SQL Server a la red de usuarios, como mejora futura se recomienda añadir una API intermedia, que podría alojarse en esta misma VM.

### Sistema operativo y software

- **Sistema operativo propuesto:** Windows Server 2022 (64 bits), si está disponible en las imágenes autorizadas de Proxmox.
- **Software:** SQL Server 2022 Express para evaluación académica, con herramientas de administración opcionales (SSMS puede instalarse en una estación administrativa, no necesariamente en el servidor).
- **Dependencias del cliente:** Windows con soporte para `.NET 10` y Windows Forms. El proyecto apunta a `net10.0-windows` y usa `Microsoft.Data.SqlClient 6.1.1`.
- El código configura Integrated Security. Antes de conectar clientes remotos se debe acordar un método de autenticación y permisos; no conviene abrir el puerto de base de datos públicamente.

La versión exacta de SQL Server no está fijada en el código fuente: SQL Server 2022 Express es una propuesta para el despliegue piloto, pendiente de compatibilidad y autorización del docente.

### Recursos preliminares solicitados

| Recurso | Solicitud | Justificación |
| --- | ---: | --- |
| vCPU | 2 | Adecuado para una carga académica pequeña y pocas conexiones simultáneas. |
| RAM | 4 GB | Base para Windows Server y SQL Server Express en evaluación; puede requerir aumento según la imagen y los servicios instalados. |
| Almacenamiento | 40 GB | Sistema operativo, instalación de SQL Server, base de datos pequeña y espacio para copias de seguridad iniciales. |

Los recursos consideran una instancia de demostración y pruebas de varios usuarios, no uso público de alta concurrencia. Solicitar más almacenamiento si se planea conservar muchas partidas, registros o respaldos.

### Base de datos

- **Motor propuesto:** Microsoft SQL Server 2022 Express.
- **Base:** `NEXUS_DB`.
- El repositorio incluye esquema, datos iniciales, índices y la capa de acceso con `Microsoft.Data.SqlClient`. La versión del motor del servidor debe acordarse y verificarse antes de asignar la VM.

### Conexión de usuarios y aplicaciones

- El ejecutable Windows Forms se ejecuta en los equipos clientes.
- La aplicación se conectaría a SQL Server por la red privada del laboratorio/Proxmox usando el nombre o IP interna de la VM.
- El proyecto admite configurar el servidor con `NEXUS_SQL_SERVER`; actualmente el valor por defecto es `.\SQLEXPRESS`, pensado para SQL Server local.
- Para acceso remoto hay que configurar la instancia, TCP/IP, firewall y credenciales de forma coordinada. Restringir el acceso a la subred del curso.
- **Mejora recomendada antes de una implementación más amplia:** usar una API entre el cliente y SQL Server para validar solicitudes y evitar dar acceso SQL directo a cada cliente.

### Validación requerida antes de declarar listo

1. Desplegar VM y SQL Server Express autorizado.
2. Configurar conexión y permisos para la base `NEXUS_DB`.
3. Ejecutar la aplicación desde al menos un cliente Windows y confirmar que inicializa/encuentra el esquema.
4. Crear partida, guardar, cerrar cliente, volver a iniciar y continuar la misma partida.
5. Confirmar el estado de guardado y revisar errores de conexión. El análisis del código no sustituye esta prueba en infraestructura real.

## Solicitud B — Proyecto semestral

No se proporcionó el nombre, arquitectura ni tecnologías del proyecto semestral en esta solicitud. Para no atribuirle componentes o versiones que no se han confirmado, se deja esta ficha lista para completar con su equipo.

| Pregunta | Propuesta a completar |
| --- | --- |
| Nombre del proyecto | [Completar] |
| Componentes que requieren servidor | [API / sitio web / servicio / base de datos / archivos u otros] |
| Sistema operativo | [Completar según plataforma y dependencias] |
| Software y runtime | [Lenguaje, runtime, servidor web, contenedores u otros] |
| vCPU | [Completar con estimación de usuarios y carga] |
| RAM | [Completar según aplicación y motor de datos] |
| Almacenamiento | [Completar con aplicación, datos y respaldos] |
| Motor y versión de base de datos | [Completar; confirmar si usa SQL, NoSQL o no requiere base de datos] |
| Conexión de usuarios/aplicaciones | [Navegador / cliente / API / red interna; indicar puertos y restricciones] |
| Justificación de recursos | [Usuarios esperados, pruebas, tamaño de datos, servicios instalados] |
| Responsable técnico | [Completar] |

### Guía para dimensionar la segunda solicitud

Estimar para la carga de prueba acordada con el docente y considerar por separado el consumo del sistema operativo, la aplicación, la base de datos y los respaldos. Si el producto semestral tiene arquitectura distinta a NEXUS, no reutilizar automáticamente su sistema operativo, motor o configuración de red.

## Decisión solicitada

Se solicita revisión docente de la arquitectura propuesta para NEXUS y autorización de una VM de prueba con los recursos preliminares indicados. La ficha del proyecto semestral debe completarse antes de solicitar su asignación. La asignación no se considera aprobada hasta recibir esa autorización.

## Referencias de NEXUS

- [Proyecto Windows Forms](Nexus_1_WinForms/Nexus_1_WinForms.csproj)
- [Repositorio de datos](Nexus_1_WinForms/RepositorioNexus.cs)
- [Esquema NEXUS_DB](Nexus_1_WinForms/NEXUS_DB.sql)
- [Evaluación de base de datos](DATABASE_ASSESSMENT.md)
