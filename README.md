# Move Snack

Aplicación de escritorio para organizar bloques de trabajo y elíptica durante la jornada, con alarmas visuales, sonido configurable y registro diario en Markdown.

![Captura de Move Snack](multi/move-snack-captura.png)

## Qué incluye

- Configuración de bloques de trabajo y minutos de elíptica antes de iniciar.
- Alarma de fin de trabajo para arrancar la elíptica.
- Alarma de fin de elíptica para cerrar el ciclo.
- Modales grandes centrados con imágenes aleatorias de `multi/finalizar`.
- Sonido de reloj de fondo durante la elíptica con opción de activar o desactivar.
- Cálculo aproximado de calorías quemadas según minutos de elíptica.
- Recuperación de sesión si la app se cierra.
- Reporte diario en Markdown dentro de `Documents/MoveSnack/Logs`.

## Estructura útil

- `SedentaryBreakTracker.App`: código fuente principal WPF.
- `multi`: imágenes, sonidos y captura de pantalla.
- `installer`: script de Inno Setup para generar el instalador.

## Instalador

El instalador se genera con Inno Setup usando:

- `installer/koshi_break_tracker.iss`

## Salidas y datos de usuario

- Sesión temporal: `Documents/MoveSnack/current_session.json`
- Configuración: `Documents/MoveSnack/settings.json`
- Reportes: `Documents/MoveSnack/Logs`

## Tecnologías

- .NET 8
- WPF
- Inno Setup

## Publicación

Repositorio remoto esperado:

`https://github.com/edwinsacrecinos/MoveSnack.git`
