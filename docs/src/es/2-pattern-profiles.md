<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Perfiles de difracción

Esta página describe los propios "datos de perfil" (el conjunto de datos medido) que maneja PDIndexer, y cómo cargarlos, mostrarlos y exportarlos. El procesamiento aplicado después de la carga —suavizado, sustracción de fondo, etc.— se realiza en la ventana [Parámetros del perfil](4-profile-parameter.md). Para la lista completa de extensiones de archivo admitidas, consulte [Formatos de archivo](appendix/file-formats.md).

![Ventana principal de PDIndexer con un perfil en el centro y las listas de perfiles y cristales a la derecha.](../assets/cap-es-auto/FormMain.png)

## Qué es un perfil

Un perfil es un conjunto de datos unidimensional de "eje horizontal frente a intensidad" obtenido de una medición de difracción de polvo. El eje horizontal se expresa de una de las siguientes maneras, según la geometría de medición:

- \( 2\theta \) (ángulo de difracción) para la difracción dispersiva en ángulo (difracción de rayos X ordinaria)
- Energía para las mediciones dispersivas en energía (rayos X blancos, detección SSD)
- Tiempo de vuelo para el método de tiempo de vuelo (TOF) de neutrones
- En todos los casos, los datos también pueden manejarse internamente tras convertirlos al espaciado de red \( d \) o al vector de dispersión \( q \)

El eje vertical es la intensidad de difracción, que puede mostrarse como `Cuentas brutas` o como cuentas divididas por el tiempo de exposición en segundos (`Cuentas por paso (CPS)`), en escala lineal o logarítmica (consulte `Eje vertical` en la página de la [Ventana principal](1-main-window.md)). El eje de energía de los neutrones no está disponible por el momento porque la conversión es incorrecta. Utilice TOF o d.

## Formatos de entrada admitidos

`Archivo` ▸ `Leer perfil(es)` carga el formato propio de PDIndexer, así como la salida de otros programas y formatos de texto genéricos.

| Extensión | Contenido |
| --- | --- |
| `pdi` / `pdi2` | Formato de perfil nativo de PDIndexer (incluye la configuración de ejes y la información de procesamiento) |
| `csv` | Salida de WinPIP (separado por comas) |
| `chi` | Salida de Fit2D |
| `tsv` | Texto separado por tabulaciones |
| `ras` | Formato Rigaku (RAS) |
| `nxs` | Formato NeXus |
| `npd` / `xbm` / `rpt` (`rpf`) | Datos brutos de SSD (detector de estado sólido) |
| Otro texto | Cualquier texto de dos columnas ángulo (o valor d)–intensidad es generalmente legible |

!!! note "Lectura de texto genérico"
    Los archivos almacenados como texto ángulo–intensidad normalmente pueden leerse aunque no sean uno de los formatos estándar anteriores. Si no se puede determinar el tipo de eje horizontal o la longitud de onda/energía, especifíquelos en el cuadro de diálogo `Conversor de datos` que se describe a continuación.

La especificación detallada de cada formato se recoge en [Formatos de archivo](appendix/file-formats.md).

## Cómo cargar

Los perfiles pueden cargarse de varias maneras.

- **Menú** — `Archivo` ▸ `Leer perfil(es)`. Se pueden seleccionar varios archivos a la vez.
- **Arrastrar y soltar** — Suelte archivos desde el Explorador sobre la ventana principal.
- `Vigilar portapapeles` — Cuando `Opciones` ▸ `Vigilar portapapeles` está activado, los perfiles/cristales copiados desde otras aplicaciones (p. ej. IPAnalyzer o CSManager) se importan automáticamente.
- `Vigilar archivo` — Cuando `Opciones` ▸ `Vigilar archivo` está activado y se elige una carpeta con `Establecer directorio a vigilar`, los archivos de perfil `pdi` recién creados en esa carpeta se leen automáticamente. Esto resulta cómodo para la visualización en tiempo real durante una medición continua.

!!! tip "Alinear el eje horizontal automáticamente"
    Marcar `Tras leer el perfil, cambiar el eje horizontal` cambia la visualización del eje horizontal para que coincida con el perfil recién cargado inmediatamente después de leerlo.

## Modo Single Profile frente a Multi Profiles

Cambie el modo de visualización con `Perfil único/múltiple` en el lado derecho de la ventana principal.

- `Perfil único` — Cargar un perfil nuevo reemplaza los datos anteriores; solo se muestra un perfil a la vez.
- `Múltiples perfiles` — Los perfiles cargados se superponen. Use `Incremento de intensidad por perfil` para desplazar ligeramente la intensidad de cada perfil de modo que varias curvas sean más fáciles de distinguir. Al activar `Cambiar color automáticamente` se asigna un color de dibujo a cada perfil automáticamente.

## Lista de comprobación de perfiles

La lista `Perfil` en el lado derecho de la ventana principal muestra todos los perfiles cargados.

- Solo los perfiles marcados se dibujan en el visor central. Use `Activar/desactivar todo` para alternarlos todos a la vez.
- Haga clic en la columna `Color` para cambiar el color de dibujo de cada perfil.
- Reordene las entradas de la lista para ajustar el orden de dibujo de la superposición.
- La lista está deshabilitada en el modo `Perfil único` y muestra varios perfiles en el modo `Múltiples perfiles`.

Los ajustes de perfil más detallados (nombre, estilo de línea, suavizado, sustracción de fondo, corrección de ejes, operaciones de perfil, etc.) se realizan en la ventana [Parámetros del perfil](4-profile-parameter.md), que se abre marcando la casilla `Parámetro de perfil` debajo de la lista.

## Cuadro de diálogo Data Converter

Cuando carga un archivo de texto genérico cuyo tipo de eje horizontal no se puede determinar, o datos brutos de SSD (dispersivos en energía), se abre el cuadro de diálogo `Conversor de datos` para que pueda especificar el eje horizontal de los datos que se leen y sus parámetros asociados.

![Cuadro de diálogo Data Converter con la configuración del eje horizontal, el tiempo de exposición y las opciones EDX.](../assets/cap-es-auto/FormDataConverter.png)

El cuadro de diálogo establece los siguientes elementos.

| Elemento | Contenido |
| --- | --- |
| Configuración del eje horizontal | Especifica el tipo de eje horizontal de los datos (longitud de onda/energía de rayos X, 2θ, longitud/ángulo de TOF de neutrones, etc.) y los parámetros de fuente correspondientes. |
| `Tiempo de exposición (por paso)` | Tiempo de exposición (medición) por paso de datos, en segundos. Se usa para la conversión a CPS; los valores ≤ 0 se tratan como 1. |
| `Deconvolución` | La eliminación de Kα2 se ha trasladado al formulario [Parámetros del perfil](4-profile-parameter.md). Para eliminarla, seleccione Kα1 como fuente de rayos X. |
| `Corte de baja energía` en `Para datos SSD (*.rpf, *.npd, *.xbm, *.nxs)` | Descarta el lado de baja energía del espectro EDX por debajo del umbral (eV) situado a la derecha. |

Cuando el tipo de eje horizontal es dispersivo en energía (rayos X blancos, EDX), introduzca los coeficientes de calibración de energía de `E = a₀ + a₁ n + a₂ n²` (E: energía en eV, n: número de canal) para convertir los números de canal en energía. Haga clic en `Aceptar` para aplicar la configuración y convertir los datos, o en `Cancelar` para abortar la importación. Para `nxs`, los coeficientes se definen por separado para cada detector. Tanto los coeficientes como el umbral de corte de baja energía se expresan en función de eV, independientemente de la unidad mostrada. Al nombre de cada perfil importado se le añade el número del detector (por ejemplo, `ch00`).

También puede obtener los coeficientes de `nxs` de un archivo de texto con el historial de calibraciones. Pulse `Historial de calibración…` y seleccione una entrada. El formato del archivo se muestra a continuación. En la columna `Historial`, seleccione qué detector del historial (`d1`, `d2`, …) corresponde a cada detector de la medición (`ch00`, `ch01`, …). Al principio, `d2` está asignado a `ch00` y `d1` a `ch01`; su selección se recuerda. El texto que sigue a `#` o `;` es un comentario. Si no se puede leer alguna línea, se descarta el archivo completo.

```text
[May 2025]
a0_d1 = 12.0
a1_d1 = 40.15
a2_d1 = -7.2E-06
```

## Exportación de perfiles

- `Archivo` ▸ `Guardar perfil(es)` — Guarda todos los perfiles cargados en el formato `pdi2` nativo de PDIndexer. La configuración de ejes y la información de procesamiento se conservan.
- `Archivo` ▸ `Exportar el/los perfil(es) seleccionado(s)` — Exporta perfiles en uno de los siguientes formatos:
  - `como archivo CSV (valores separados por comas)` — Guarda los perfiles marcados como valores separados por comas (X, Y), ya sea todos juntos en un archivo o un archivo por perfil. Tras elegir el destino, responda `Sí` para combinarlos o `No` para guardarlos por separado. X es la coordenada del eje horizontal mostrado. Los números siempre usan `.` como separador decimal, independientemente de la configuración regional. Cuando el eje de intensidad es logarítmico, puede exportar las intensidades en escala lineal (opción predeterminada) o los valores mostrados (log10). Si guarda un archivo por perfil, se le pedirá una sola confirmación antes de sobrescribir los archivos del mismo nombre.
  - `como archivo TSV (valores separados por tabuladores)` — Guarda el mismo contenido separado por tabuladores.
  - `como archivo GSAS` — Escribe el perfil seleccionado en el formato de datos GSAS (Rietveld). La exportación solo es posible cuando el eje horizontal es 2θ o TOF de neutrones. La intensidad se escribe en escala lineal y el TOF en µs. Si no hay errores medidos y algún punto tiene intensidad negativa, no se escribe el archivo. Para los puntos sin error medido, se escribe como error √I en el caso de cuentas y √(I/T) en el de CPS (T es el tiempo de exposición por paso).

!!! note "Guardar la figura"
    Para guardar la figura representada en lugar de los datos del perfil, use `Archivo` ▸ `Copiar al portapapeles` o `Archivo` ▸ `Guardar como metarchivo` (EMF). EMF es un formato vectorial que puede importarse en PowerPoint y Word.
