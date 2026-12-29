# Camping Sierra Verde

Entrega final de Interacción Persona-Ordenador I (UCLM, curso 2026/27): aplicación de escritorio para gestionar un camping.

Hecho por Rodrigo Muñoz Martín y Javier Villanueva Crespo.

## Cómo ejecutarlo

1. Abre `CampingSierraVerde/CampingSierraVerde.sln` con Visual Studio (la edición Community vale).
2. Pulsa F5.
3. Entra con el usuario `lmartin` y la contraseña `ipo1`.

Está hecho en WPF con C# y .NET Framework 4.7.2. Los datos son de prueba y los cambios no se guardan al cerrar.

## Qué se puede hacer

- Ver el resumen del día y los avisos en el panel de inicio.
- Consultar el plano del camping por fechas, gestionar parcelas y bungalows y cambiar las tarifas.
- Crear, modificar y cancelar reservas, verlas en el planning semanal y registrar llegadas y salidas.
- Gestionar monitores y actividades, sin solapes de horario.
- Cambiar el tema, el tamaño de la interfaz y los textos de ayuda.
- Abrir la ayuda con F1.

Hay más detalles en `leeme.txt`.

## Cómo está organizado

- `Ventanas/`: login, ventana principal, formularios y diálogos.
- `Paginas/`: una página por sección del menú.
- `Controles/`: controles de usuario propios (plano, planning, tarifas...).
- `Modelo/` y `Datos/`: clases de dominio y datos de prueba en XML.
- `Temas/` y `Estilos.xaml`: colores y estilos comunes.

## Bocetos del Hito 1

En `bocetos/png/` están las diez pantallas hechas con Balsamiq y en `bocetos/bmml/` sus archivos editables.
