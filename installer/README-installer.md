# Instalador de Kōshi Break Tracker

## Publicar la app

```powershell
dotnet publish SedentaryBreakTracker.App\SedentaryBreakTracker.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false
```

Salida esperada:

`SedentaryBreakTracker.App\bin\Release\net8.0-windows\win-x64\publish\`

## Crear instalador con Inno Setup

1. Instala Inno Setup 6 en Windows.
2. Abre `installer\koshi_break_tracker.iss`.
3. Ajusta `SourceDir` si publicaste en otra carpeta.
4. Compila el script desde Inno Setup.

El instalador generara accesos directos en escritorio y menu inicio.

## Nota importante

Para esta app WPF es preferible empaquetar la carpeta completa publicada y no el modo `single-file`. Con la carpeta completa, el ejecutable y sus dependencias quedan instalados juntos y los accesos directos funcionan de forma mas estable.
