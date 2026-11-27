# Sonido de los cinco biomas

La muestra dura veinte segundos. Cada tramo empieza con música y ambiente de un escenario. Dos segundos después se escucha la respuesta del terreno. La mezcla usa los volúmenes predeterminados del juego. [Escuchar la comparación](cinco_biomas.wav)

| Desde | Región y nivel inicial | Música y entorno | Al activar el terreno |
| --- | --- | --- | --- |
| 0 s | Aguas de Junco · 1-01 | Cuerdas pulsadas, percusión de madera y arroyo | El géiser suelta cinco burbujas ascendentes. |
| 4 s | Valle Nevado · 2-01 | Celesta, viento irregular y campanas lejanas | El cristal se agrieta y queda un repique agudo. |
| 8 s | Selva del Manantial · 3-01 | Marimba, bongós e insectos nocturnos | Cuatro golpes de madera acompañan el roce de las hojas. |
| 12 s | Cráter de Basalto · 4-01 | Percusión grave a contratiempo y una caldera con brasas | Un impacto de roca se deshace en tres golpes menores. |
| 16 s | Ciudadela del Eclipse · 5-01 | Compás de seis pulsos, campanas de vidrio y un acorde suspendido | El obelisco responde con tres notas ascendentes. |

## Recorrido en el juego

Antes de este cambio, Basalto reproducía la partitura y el viento del desierto. Eclipse repetía el paisaje nevado. Los cinco terrenos usaban el sonido de una fusión. Las tres primeras regiones conservan sus composiciones originales. Los cinco terrenos tienen ahora una respuesta propia cuando el jugador activa su poder. La primera activación se habilita a los cuatro segundos y las siguientes tienen una recarga de 13,5 segundos. Después del escenario 5-08, terreno y sonido siguen la misma rotación que el arte de la campaña.

La entrada y la salida de la arena funden la música durante unos 0,71 segundos y el paisaje sonoro durante 0,5 segundos. La señal de jefe sustituye la partitura y mantiene el ambiente de la región. La siguiente oleada ordinaria recupera la música de combate. El resultado devuelve al jugador la música del refugio y su arroyo.

Música y ambiente obedecen a sus respectivos volúmenes. El control de ambiente también regula la respuesta del terreno. La pausa conserva el punto de reproducción. Al volver de otra aplicación, el menú de pausa sigue abierto hasta que el jugador toca Continuar. El ajuste de movimiento reducido mantiene las pistas audibles. Unity reanuda las fuentes pausadas con su posición anterior. [Referencia de Unity](https://docs.unity3d.com/jp/current/ScriptReference/AudioSource.UnPause.html)

## Medición reproducible

Desde la raíz del repositorio, `python -B playtest/biome_audio/audit.py` regenera los 15 WAV en un directorio temporal, los compara byte a byte con los del juego y crea la muestra y las métricas. Requiere Python 3 y NumPy. Las partituras, timbres y ruidos proceden de los dos sintetizadores del proyecto. [Generador original](../../art_pipeline/generate_audio_pack.py) · [Paisajes y respuestas](../../art_pipeline/generate_biome_audio.py)

Los 15 archivos son mono PCM de 16 bits a 22.050 Hz. Sus picos quedan por debajo de escala completa y alcanzan de −26,4 a −14,5 dBFS RMS. La muestra de las cinco mezclas alcanza −7,3 dBFS de pico. Los cuatro bucles nuevos pasan la comprobación de continuidad entre la última muestra y la primera. El umbral es 1,5 veces el percentil 99 de la variación habitual entre muestras consecutivas. El archivo CSV registra el valor de cada borde, su referencia y el SHA-256 de cada WAV. [Mediciones por archivo](niveles.csv)

Los nueve recursos añadidos ocupan 2.537.468 bytes como WAV fuente. En Android, los cuatro bucles se importan como Vorbis para reproducción en streaming y los cinco gestos como clips cortos ADPCM. Este tamaño corresponde a los originales PCM. [Carga de audio en Unity](https://docs.unity3d.com/es/current/ScriptReference/AudioClipLoadType.Streaming.html)

Los ocho casos de PlayMode pasaron en la candidata con GPU. Recorrieron las cinco arenas y la primera del siguiente ciclo. Verificaron el clip y el volumen de las fuentes en el mezclador, el disparo y la recarga de cada poder, el regreso al refugio, la pausa durante la transición, el silencio y las oleadas 5 y 6 de Horda. La muestra de escucha se mezcla a partir de los WAV originales y sirve para comparar los timbres. [Pruebas de integración](../../unity_project/Assets/_Project/Tests/PlayMode/BiomeAudioPlaytest.cs)
