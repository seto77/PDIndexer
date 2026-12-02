<!-- 261201Cl added -->
# Búsqueda de fases

![Búsqueda de fases](../assets/cap-es-manual/FormPhaseFinder.png)

La Búsqueda de fases busca en la base de datos (AMCSD y, opcionalmente, COD) los cristales que explican los picos de un perfil y los muestra empezando por el más probable. Al seleccionar un candidato, sus líneas de difracción se superponen al perfil, de modo que se puede comprobar antes de añadirlo a la lista de cristales.

Se abre con el botón `Búsqueda de fases (K)` de la barra de herramientas de la ventana principal o con `Ctrl+Shift+K`.

!!! note "Eje horizontal"
    La búsqueda usa los valores d, por lo que la fuente y la longitud de onda (el ángulo de difracción en EDX, la longitud de vuelo en TOF, etc.) deben estar bien configuradas. Compruébelas en [Parámetros del perfil](4-profile-parameter.md).

## Procedimiento básico

1. Seleccione un perfil en la ventana principal.
2. Pulse `Buscar`. Los picos se detectan automáticamente (círculos rojos) y se muestran los candidatos. La primera vez, la preparación de la base de datos tarda un poco.
3. Seleccione un candidato para mostrar sus líneas en el perfil.
4. Pulse `▸` a la izquierda de un nombre para abrir las entradas de la fase (distintos autores, temperaturas, presiones y composiciones). Seleccione una entrada para mostrar las líneas con sus constantes de red.
5. Pulse `Añadir a la lista de cristales` para añadir el candidato seleccionado a la lista de cristales. La lista no cambia hasta entonces.

## Picos para la búsqueda

| Ajuste | Descripción |
| --- | --- |
| `Automático` | Detecta los picos automáticamente, empezando por los más intensos. El número depende de `Sensibilidad` (hasta 8, 14 y 24 con baja, media y alta). |
| `Manual` | Pulse `Elegir en el perfil` y elija picos en el perfil. Basta un solo pico. |
| `Copiar los picos automáticos` | Copia los picos detectados automáticamente en la selección manual, para editarlos antes de buscar. |
| `Excluir los picos de los cristales marcados (N)` | No usa los picos explicados por los cristales marcados en la lista de cristales ([Buscar la siguiente fase](#next)). Solo aparece cuando hay marcado un cristal con átomos. |

En la selección manual se usan las siguientes operaciones. Pulse `Esc` para terminar.

| Operación | Función |
| --- | --- |
| `Ctrl`+clic o doble clic | Añadir un pico (se ajusta al máximo cercano, salvo con `Alt` pulsada) |
| Clic | Seleccionar un pico |
| `Ctrl`+clic derecho | Eliminar un pico |

Tras la primera búsqueda, el resultado se actualiza automáticamente con cada pico elegido.

## Elementos

`Elementos...` abre la tabla periódica. Elija los elementos que deben estar presentes (azul) y los que no (rojo), y pulse `OK`. Si se conocen los elementos de la muestra, indicarlos reduce mucho los candidatos. Para permitir, por ejemplo, solo Si y O, ponga todos los elementos en rojo y vuelva a poner Si y O en amarillo.

## Opciones

| Opción | Descripción |
| --- | --- |
| `Tolerancia de d` | Un valor d observado coincide con uno de la base de datos cuando su diferencia relativa está dentro de esta tolerancia. El valor predeterminado es 0,5 %. |
| `Escalado de la red` | Para muestras con la red contraída o expandida (alta presión, alta temperatura, etc.), todos los valores d de un candidato se escalan en la misma proporción. Un intervalo mayor aumenta también las coincidencias casuales. |
| `Sensibilidad` | Una sensibilidad mayor detecta picos más débiles. |
| `Comparar las líneas de los candidatos con el perfil` | Usa las intensidades, además de las posiciones de las líneas, para ordenar los candidatos (solo para perfiles en 2θ con rayos X monocromáticos). Desactívelo si las intensidades no son fiables, p. ej. con textura fuerte. |
| `Buscar de nuevo con cada cambio` | Tras la primera búsqueda, busca de nuevo automáticamente cada vez que cambian los picos, los elementos, etc. |
| `Buscar también en COD` | Busca en COD (unas 500 000 entradas) además de AMCSD. Se descarga sin preguntar si falta o no es la última versión, y se carga en el primer uso tras cada inicio; ambas cosas tardan (`Detener` no detiene la descarga). COD contiene muchos compuestos (también orgánicos) que solo explican una parte de los picos y pueden quedar arriba por azar, así que especifique los elementos (p. ej. excluir C). La carga de COD tarda alrededor de un minuto y usa unos 3 GB de memoria. |

## Tabla de resultados

| Columna | Descripción |
| --- | --- |
| `Cristal` | Las entradas con el mismo nombre y grupo espacial se agrupan en una fase. El número de entradas se indica entre paréntesis. |
| `Coinc.` | Número de picos coincidentes / número de picos usados en la búsqueda. Se comparan con las 16 líneas más intensas del candidato en el intervalo medido. |
| `Concord.` | De 0 a 100. Parte de las alturas de los picos usados que la fase explica, menos las líneas esperadas que faltan en el perfil. Las líneas ocultas por otros picos no se penalizan. |
| `Desviación` | Raíz cuadrática media de las diferencias relativas de d de los picos coincidentes. |
| `Escala` | Escala aplicada a la red del candidato para ajustarla a la medida (si se usa `Escalado de la red`). |

Las fases mucho menos probables que las demás y las fases de los cristales marcados (mientras sus picos estén excluidos) normalmente están ocultas. Con `Mostrar N más` se muestran.

!!! warning "Significado de la concordancia"
    La concordancia no es una probabilidad ni una fracción de fase, y no se puede comparar entre perfiles.

Al seleccionar un candidato, las marcas del perfil significan lo siguiente. Si los candidatos no se compararon con el perfil (opción desactivada, o EDX, TOF, neutrones, electrones, etc.), todas las líneas llevan un ◇ naranja, haya o no un pico.

| Marca | Significado |
| --- | --- |
| ◇ naranja | Hay un pico correspondiente |
| ◇ gris | Dudoso (oculto por otros picos, o débil) |
| × roja | Más bajo de lo esperado, o sin pico |

## Buscar la siguiente fase {#next}

En una mezcla se pueden excluir los picos de las fases ya halladas y buscar la siguiente fase con los picos restantes.

1. Pulse `Añadir a la lista de cristales` para un candidato. `Excluir los picos de los cristales marcados (N)` se activa automáticamente (salvo si ya lo ha cambiado usted), y las marcas de los picos explicados por la fase quedan huecas.
2. Se muestran los candidatos para los picos restantes. Los picos excluidos se sustituyen por los siguientes en intensidad.
3. Añada la fase hallada y repita hasta que no queden picos sin explicar.

Los picos excluidos son los que explican los **cristales marcados** de la lista de cristales. Una sustancia conocida desde el principio, como un patrón de presión, se puede excluir marcándola en la lista. Desmarque un cristal para recuperar sus picos. Cuanto mejor ajustadas estén sus constantes de red, con más exactitud se excluyen sus picos.

!!! tip "Si no se encuentra la segunda fase o las siguientes"
    En muestras con muchas líneas solapadas (p. ej. rocas), la segunda fase y las siguientes pueden no aparecer en los primeros puestos. Pruebe a indicar los elementos, a elegir solo los picos que no se solapan, o a aumentar `Sensibilidad`.

## Cómo se ordenan los candidatos

Con `Comparar las líneas de los candidatos con el perfil` activado, los candidatos se ordenan según la siguiente puntuación.

$$ \text{puntuación} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

\(n\) es el número de picos usados, \(K\) el número de picos coincidentes, \(A\) la concordancia (0 a 1), \(\delta\) la desviación y \(t\) la tolerancia. Para la concordancia, las intensidades del candidato se multiplican por un factor común \(s\), elegido para maximizar el valor siguiente.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) y \(C_p\) son las alturas observada y calculada de los picos usados. Mientras se excluyen los picos de los cristales marcados, \(H_p\) es la altura que queda tras restar la contribución de esos cristales (\(h_j\) no cambia). \(I_j\), \(h_j\) y \(\sigma_j\) son la altura calculada de una línea del candidato, la altura observada en su posición y el ruido. El segundo término es la penalización por las líneas esperadas que faltan. Las alturas observadas mayores, debidas a líneas de otras fases, no se penalizan, por lo que sirve para mezclas.

Con la opción desactivada, los candidatos se ordenan según el número de picos coincidentes, la desviación y si las líneas coincidentes son líneas intensas del candidato. En EDX, TOF, neutrones y electrones solo cuentan el número de picos coincidentes y la desviación.

## Notas

- Solo se pueden comparar perfiles medidos en 2θ con rayos X monocromáticos. En EDX, TOF, neutrones y electrones solo se usan las posiciones, y se comparan con las 16 líneas más intensas para rayos X.
- La base de datos solo contiene líneas con d > 0,8 Å. Los picos con d menor no coinciden con ningún candidato; no los incluya en la selección manual.
- Las fases con la misma estructura y redes parecidas (soluciones sólidas, etc.) pueden ser difíciles de distinguir. Considere también las constantes de red y la composición.
- Las fases que no están en la base de datos no se pueden encontrar.
- Los candidatos son solo propuestas. Confírmelos, p. ej., refinando las constantes de red ([Ajuste de picos de difracción](6-fitting-diffraction-peaks.md)) o con un análisis Rietveld.
