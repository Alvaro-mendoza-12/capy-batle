# Capy Battle · Lab 54

## Prueba de la isla

La versión de laboratorio para Android 2.0.0-lab.054 actualiza la Lab 53 con el mismo identificador y certificado de prueba. Reutiliza el reproductor instalado de Unity y las clases Android de la Lab 53. El paquete de Alisios sí incluye los cambios de esta carpeta de Godot. El APK de laboratorio se distribuye aparte y no se debe enviar a Play.

La espera y el globo consumen 15 segundos activos cada uno. El resultado se escribe una vez por ronda al quedar eliminado el equipo o al ganar. Los derribos, el abandono con el personaje vivo y la práctica no cierran una partida competitiva. Si quedan aliados vivos, observar hasta que el equipo termine para registrar su resultado. La escala de clasificación conserva el total de participantes previsto por Unity.

Con el medidor activado en los ajustes gráficos, la isla muestra los FPS y el tiempo P95 en el puerto y el vuelo. Durante la partida se puede consultar la última muestra al abrir los ajustes gráficos. El tiempo P95 indica cuántos milisegundos, como máximo, tardaron 95 de cada 100 cuadros de la muestra. El medidor funciona localmente y no envía datos.

## Comprobaciones reproducibles en Linux

Desde la raíz con Godot 4.8 y los recursos móviles disponibles, usar un perfil temporal independiente.

```sh
T=$(mktemp -d)
for caso in validar embarque reloj_real medir
do
    XDG_DATA_HOME="$T/$caso" godot --headless --path godot_alisios -s "$PWD/tools/alisios/lab54/$caso.gd" -- --movil --partida --heroe=3 --modo=0
done
```

Para repetir la comparación de carga de 60 participantes usar el mismo script medir.gd y sustituir el modo por 2 en ambas revisiones. El ensayo mide el tiempo de CPU de mostrar() con una colocación fija de actores. Los FPS de un teléfono solo se pueden medir en el dispositivo. Revisar también los registros de aserción y las salidas que no lleguen al mensaje de éxito.

## Android

Probar en terminal real la actualización sin desinstalar la Lab 53, la cubierta horizontal, el héroe equipado, la cancelación, las interrupciones y la vuelta tras morir. Recorrer el puerto, el descenso, los pueblos y Ámbar. Verificar en Unity que se importe exactamente una partida y que el premio respete los límites del perfil. El objetivo interno de 30 FPS y 50 ms de P95 aún debe validarse en los equipos de destino.
