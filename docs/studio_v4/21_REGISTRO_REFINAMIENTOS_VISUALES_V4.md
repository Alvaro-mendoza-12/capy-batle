# Registro y evidencia de refinamientos Studio V4

El [CSV](studio_v4_refinements_catalog.csv) contiene **50.479 casos de la matriz visual**, con 50.479 identificadores únicos, cero filas con campos vacíos y cero repeticiones exactas de los cinco campos de contenido. La matriz conserva su valor como inventario de combinaciones que pueden probarse.

El [generador](../../tools/generate_studio_v4_refinements_catalog.py) multiplica las mismas capas y propiedades por escenarios, niveles, cuadros y resoluciones. Por ejemplo, su grupo de 6.076 filas de bisel aplica siete capas comunes a 124 composiciones en siete tamaños. La combinación añade una fila al registro aunque la implementación sea compartida. También enumera botones por índices y registra pases hipotéticos sobre PNG ya existentes. Los identificadores y los nombres de archivos no acreditan cambios independientes ni ejecuciones de prueba.

## Inventario de casos

| Categoría | Filas |
| --- | ---: |
| Enemigos y jefes | 9.720 |
| Composición adaptable | 6.944 |
| Mercado, boutique y minijuegos | 6.720 |
| Estados de héroes | 6.300 |
| Interacción de controles | 6.125 |
| Capas de bisel | 6.076 |
| Arena 2.5D | 5.184 |
| Texturas | 2.068 |
| Shaders, materiales e iluminación | 792 |
| Tiras idle | 200 |
| Cuadros reservados a combate | 200 |
| Emblemas de clase | 150 |

## Cantidades trazables

Desde `df1931f` hasta `fdf0f21` se añadieron **47 PNG con SHA-256 distintos y un shader nuevo** en `Assets/_Project/Resources`, con dos familias principales de imágenes. Hay 29 tiras RGBA de 1.024 × 128, 24 de reposo y cinco de enemigos. Hay 18 PNG adicionales de interfaces y entornos, entre ellos seis emblemas. El repo también incorpora 20 vistas GPU de 1.080 × 1.920 y cambios de presentación en 14 archivos C# existentes más un controlador nuevo. Estas cifras describen recursos, evidencias y archivos, con posibles cruces entre categorías. El repositorio no conserva correspondencia individual entre las 50.479 combinaciones y cambios visuales independientes.

La revisión actual añadió tres correcciones comprobables en el código. El alcance del defensor usa un azul de baja opacidad, las listas de Equipo y Colección indican posición de desplazamiento, y el color de los resultados distingue victoria, derrota y abandono.
