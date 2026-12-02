<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Parámetros del perfil

Al hacer clic en el icono `Parámetro de perfil (P)` de la ventana principal se abre esta subventana. Aquí se realizan los ajustes detallados de los perfiles cargados y se aplican diversos procesamientos numéricos.

![Vista completa de la ventana de parámetros del perfil](../assets/cap-es-auto/FormProfileSetting.png)

El lado izquierdo de la ventana contiene la [lista de comprobación de perfiles](#profile), y el lado derecho se divide en tres páginas con pestañas — [Procesamiento del perfil](#profile-processing), [Configuración de ejes](#axis-setting) y [Operador de perfiles](#profile-operator). Cada paso de procesamiento se puede activar/desactivar con una casilla de verificación y se aplica en orden de arriba abajo.

!!! note
    Los ajustes realizados en esta ventana se reflejan en tiempo real sobre los perfiles de la [ventana principal](1-main-window.md). Elija la unidad de visualización del eje horizontal en la pestaña `Eje horizontal` de la ventana principal. Para los ajustes del lado del cristal, como las etiquetas de índices de las líneas de difracción, consulte [Parámetros del cristal](3-crystal-parameter.md).

---

## Lista de comprobación de perfiles {#profile}

La lista del lado izquierdo de la ventana muestra la misma información que la lista de comprobación de perfiles de la ventana principal. Al seleccionar un perfil en la lista, este se convierte en el objetivo del procesamiento y los ajustes del lado derecho de la ventana.

| Elemento | Descripción |
| --- | --- |
| `↑` `↓` (botones de flecha arriba/abajo) | Cambian el orden de los perfiles en la lista. Seleccione varias filas con `Ctrl` o `Shift` para moverlas juntas. También puede moverlas con `Alt` + `↑` / `↓`. |
| `Eliminar` | Elimina el perfil seleccionado. Si el perfil que va a eliminar se utiliza como fondo de otros perfiles, se desactiva la sustracción del fondo de esos perfiles tras pedir confirmación. |
| `Eliminar todo` | Elimina todos los perfiles. |

En el área `Propiedades básicas` situada debajo de la lista se editan los atributos básicos del perfil seleccionado.

| Elemento | Descripción |
| --- | --- |
| `Line color` | Haga clic para cambiar el color de dibujo del perfil seleccionado. |
| `Line width` | Establece el grosor de línea del perfil (`pt`). |
| `Nombre del perfil` | Establece el nombre del perfil. |
| `Comentario` | Campo de comentario de formato libre. |

---

## Procesamiento del perfil {#profile-processing}

En la pestaña `Procesamiento de perfil` se aplican diversos procesamientos numéricos al perfil seleccionado. Los pasos 1–7 se pueden habilitar de forma independiente cada uno con una casilla de verificación, y los habilitados se aplican en orden numérico.

### 1. Desplazamiento de 2θ {#two-theta-offset}

![Panel de desplazamiento de 2θ](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelTwoThetaOffset.png)

`1. Desfase de 2θ (para difractometría de dispersión angular)` corrige el ángulo de los datos dispersivos en ángulo. La expresión de corrección es una función cuadrática de \( \tan\theta \).

$$ \Delta(2\theta) = a_0 + a_1 \tan\theta + a_2 \tan^2\theta $$

Si el perfil contiene un estándar interno (una muestra con parámetros de red conocidos), pulse el botón `Calibración con un patrón interno` y siga los mensajes; los coeficientes de la función cuadrática se determinan entonces automáticamente. En el cuadro de diálogo de calibración, las posiciones de pico observadas se hacen corresponder con las posiciones de pico teóricas del estándar, y los coeficientes se ajustan. Para la calibración, ajuste el eje horizontal a 2θ en grados para la longitud de onda de la medición. Los coeficientes no cambian si hay menos reflexiones marcadas que coeficientes, si el residuo no disminuye o si los coeficientes actuales dan un residuo menor. La corrección se aplica al 2θ medido (en grados, a la longitud de onda de la medición) antes de la conversión del eje horizontal, por lo que también actúa con otros ejes, como d, y otras unidades. El desplazamiento del eje horizontal se suma después. Si el desplazamiento está activado durante la calibración, los coeficientes se eligen para que las posiciones desplazadas coincidan con las líneas del patrón (el desplazamiento pasa a a0).

![Cuadro de diálogo de calibración de 2θ](../assets/cap-es-auto/FormTwoThetaCalibration.png)

El botón `Restablecer` restablece los coeficientes de desplazamiento que haya configurado.

!!! tip
    Como estándares internos se utilizan habitualmente materiales con parámetros de red determinados con precisión, como Si o LaB₆. Después de la calibración, los valores de 2θ corregidos se utilizan directamente en todos los análisis posteriores.

### 2. Máscara e interpolación {#mask}

![Panel de máscara e interpolación](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelMaskingMode.png)

`2. Máscara e interpolación` enmascara un rango angular especificado (o un rango de energía) e interpola el perfil utilizando las intensidades fuera del rango enmascarado.

| Elemento | Descripción |
| --- | --- |
| `Definir rango de enmascaramiento` | Especifica el rango del eje horizontal que se va a enmascarar. |
| `Point No.` | Especifica el número de puntos extremos (a cada lado) usados para la interpolación. |
| `Polynomial order` | Especifica el orden del polinomio usado para la interpolación. |
| `Guardar rangos de enmascaramiento` / `Leer rangos de enmascaramiento` | Guarda los rangos de enmascaramiento configurados en un archivo, o los vuelve a leer. |
| `Eliminar` / `Eliminar todo` | Elimina un rango de enmascaramiento individual, o todos ellos. |

### 3. Suavizado {#smoothing}

![Panel de suavizado](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelSmoothing.png)

`3. Suavizado` aplica suavizado al perfil seleccionado. El algoritmo de suavizado es el método `Savitzky-Golay`.

En este método, para cada posición \(x\) de interés, se realiza un ajuste por mínimos cuadrados con un polinomio de grado `Order` sobre los datos situados dentro de \(\pm\) `Point No.` de ese punto, y el valor de la función resultante \(F(x)\) se adopta como la nueva intensidad en esa posición \(x\).

!!! note
    Cuando `Order` \(= 1\), el suavizado de Savitzky–Golay equivale a una media móvil simple. Aumentar `Order` preserva mejor las formas de los picos, mientras que aumentar `Point No.` refuerza el suavizado.

### 4. Filtro de paso de banda {#bandpass}

![Panel del filtro de paso de banda](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBandPassFilter.png)

`4. Filtro paso banda` utiliza una transformada de Fourier (FFT) para cortar las componentes por encima o por debajo de frecuencias especificadas.

| Elemento | Descripción |
| --- | --- |
| `Cortar alta frec. por encima de` | Elimina las componentes con una frecuencia superior al valor especificado (reduce el ruido de alta frecuencia). |
| `Cortar baja frec. por debajo de` | Elimina las componentes con una frecuencia inferior al valor especificado (elimina un fondo de variación lenta). |

### 5. Eliminar Kα2 {#remove-ka2}

`5. Eliminar Kα2 (si se usa Kα1 como fuente de rayos X)`: si el perfil seleccionado se midió con rayos X en los que Kα1 y Kα2 no están separadas, y se cargó especificando Kα1, al marcar esta opción se elimina la intensidad de difracción originada por Kα2.

!!! warning
    Este procesamiento solo es efectivo cuando Kα1 está seleccionada como fuente de rayos X. Compruebe y configure la unidad del eje horizontal y el tipo de radiación en la pestaña [Configuración de ejes](#axis-setting).

### 6. Fondo {#background}

![Panel de sustracción de fondo](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBackgroundSubtraction.png)

`6. Fondo` sustrae el fondo del perfil. Hay dos métodos.

#### B-Spline curve

Al pulsar `Detección automática` se calcula y se sustrae automáticamente el fondo. Con `Point No.` se establece el número máximo de puntos de control del fondo que se buscan automáticamente.

También puede cambiar los puntos de control manualmente. Arrastre con el ratón los puntos de control redondos dibujados en la ventana principal para crear una curva apropiada.

#### Reference

Puede especificar otro perfil como fondo del perfil seleccionado. Al marcar `Mostrar perfil de fondo` se muestra el perfil que se está utilizando como fondo. Solo se pueden utilizar como referencia los perfiles de la lista. Al abrir un archivo `pdi2`, se desactiva el fondo tomado de un perfil de referencia. Vuelva a seleccionar el perfil de referencia.

!!! note
    La sustracción de fondo (paso 6) queda excluida de la aplicación en bloque que realiza el botón `Aplicar a todos los perfiles (sin ajuste de fondo)` descrito más abajo.

### 7. Normalizar intensidad {#normalize}

![Panel de normalización de intensidad](../assets/cap-es-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelNormarizeIntensity.png)

`7. Normalizar intensidad` normaliza el perfil de modo que la `Media` o el `Máximo` sobre un rango especificado del eje horizontal alcance una intensidad especificada.

| Elemento | Descripción |
| --- | --- |
| `Media` / `Máximo` | Elige si se usa como referencia el promedio o el máximo dentro del rango. |
| `intensity between` | Especifica el rango objetivo del eje horizontal. |
| `to` | Especifica el valor de intensidad objetivo tras la normalización. |

### Botón Apply for all profiles {#apply-all}

El botón `Aplicar a todos los perfiles (sin ajuste de fondo)` aplica los ajustes de los pasos 1–7, **excluyendo `6. Fondo`**, a todos los perfiles a la vez.

---

## Configuración de ejes {#axis-setting}

En la pestaña `Configuración de ejes` se restablecen el tipo de eje horizontal de origen, la longitud de onda, el ángulo de salida y el tiempo de exposición del perfil seleccionado. La unidad de visualización del eje horizontal no se elige aquí, sino en la pestaña `Eje horizontal` de la ventana principal.

| Elemento | Descripción |
| --- | --- |
| `Configuración del eje horizontal` | Establece el tipo de eje horizontal de origen, la longitud de onda y el ángulo de salida; `Cambiar` los escribe de vuelta en el perfil seleccionado. Con `Desplazar` también puede desplazar todo el eje horizontal. El desplazamiento se suma en la unidad del eje mostrado (en Å si se muestra d). En los perfiles medidos en 2θ, corrija un desfase constante con a0 del [1. Desplazamiento de 2θ](#two-theta-offset): se aplica al 2θ medido, por lo que es correcto en cualquier eje. El desplazamiento es para los perfiles a los que no se aplica el desplazamiento de 2θ (dispersión de energía, TOF y otros). |
| `Exposure Time` | Establece el tiempo de exposición (`sec.`) usado en el modo CPS (`(for CPS mode)`). |
| `Configuración del eje vertical` | Ajustes relacionados con el eje vertical. |

!!! note
    Al hacer clic en `Cambiar` se escriben de vuelta en el perfil el tipo de eje de origen, el ángulo de salida, la longitud de onda y el tiempo de exposición. A diferencia del cambio de ejes de solo visualización de la ventana principal, afecta a cómo se interpretan los datos en sí. Dado que la longitud de onda y el ángulo de salida influyen directamente en el cálculo de las posiciones de las líneas de difracción, establezca los valores correctos. Aquí también puede corregir una unidad de entrada mal elegida durante la importación (los valores medidos de X no cambian).

---

## Operador de perfiles {#profile-operator}

En la pestaña `Operador de perfiles` se realiza el promediado de varios perfiles y operaciones aritméticas entre perfiles.

Tras especificar los perfiles objetivo del cálculo y la operación que desea realizar, pulse el botón `Calcular`; el resultado se añade como un nuevo perfil. Las operaciones utilizan las intensidades en escala lineal, incluso cuando el eje de intensidad es logarítmico. Si falta el error de uno de los perfiles o un punto queda fuera de su rango de medición, el error del resultado también queda sin determinar (NaN) en ese punto.

| Modo | Descripción |
| --- | --- |
| `Promedio` | Promedia varios perfiles. |
| `Perfil y valor` | Opera entre un perfil y un valor escalar. |
| `Dos perfiles` | Realiza una operación aritmética (como una suma) entre dos perfiles. |

Con `Nombre de salida del perfil` puede especificar el nombre del perfil generado (el valor predeterminado es `Resultado #01`).

!!! tip
    Esto se puede usar, por ejemplo, para promediar varias mediciones y mejorar la relación S/N, o para tomar la diferencia de dos perfiles y extraer el cambio entre ellos.
