# CAPY-BATTLE 2.0.0-beta.2

Fecha de la candidata. 21 de noviembre de 2026. Proyecto `unity_project`, escena `ThermalGrove`, Unity 6000.3.29f1.

| Función | Estado de la candidata | Evidencia |
| --- | --- | --- |
| Arranque y marca | Verificado en Unity | Presentación oficial NOVVIN, portada CAPY-BATTLE de Neon, acceso y refugio. |
| Invitado | Verificado | Un ID aleatorio se conserva entre sesiones y al cambiar de nombre o avatar. Un perfil nuevo elige acceso y recibe al Arquero. Un perfil previo continúa desde su partida. |
| Guardado Windows | Verificado en ejecutable | beta.1 importó un guardado 1.7.5 dejando intacta la partida original. beta.2 conservó el ID de invitado, el capítulo y ambos saldos de beta.1. Hay rutas distintas para el ejecutable y Play en el Editor. |
| Guardado Android | Sesión nueva y actualización verificadas en emulador | Se terminó el nivel 1-01 con tres estrellas y se obtuvo al Piromante en beta.1. El acceso al 1-02 y el saldo de 266 oro permanecieron tras reiniciar y al actualizar a beta.2 sin borrar datos. Se mantiene `com.capymergedefense.game`. |
| Perfil y avatares | Verificado en Unity | Perfil con nivel y EXP. Avatares de mascotas con estado de desbloqueo. Las formas superiores exigen evolucionar la mascota y la selección persiste. |
| Campaña y actividades | Verificado mediante pruebas automatizadas | Victoria y derrota, rutas, oleadas, fusión, formación, Reina, Pulso, inventario, Tómbola, Huerto, Cosecha y entrenamiento. En Android se verificaron la primera receta guiada, el regreso al Jardín y el premio del giro diario. |
| NOVVIN | Parcial. Servidor y consentimiento web local | Canje PKCE, permisos de perfil, credenciales exclusivas del juego, rotación, revocación y conflicto de vinculación ensayados con cuentas sintéticas. Falta activar un entorno de pruebas y completar el cliente móvil y Windows con el almacenamiento seguro, recuperación de sesión y resolución de conflicto. |
| Compras y anuncios | Pendientes de entorno de pruebas | Mercado y Recarga presentan el catálogo y los canjes locales. Los pagos reales y anuncios remunerados necesitan sus proveedores, productos y pruebas privadas. |

El registro de Windows solo se consulta para importar la partida anterior, cuando el perfil CAPY-BATTLE todavía no existe. Los guardados se validan antes de migrarlos. El checksum detecta corrupción local. Las compras y cuentas requieren validación en servidor. [Ubicación de PlayerPrefs en Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html)

## Compilaciones y pruebas

- `playtest/CAPY-BATTLE-Windows-2.0.0-beta.2.zip`. Ejecutable x64 verificado con Direct3D 11.
- `playtest/CAPY-BATTLE-Android-2.0.0-beta.2.apk`. Firma de pruebas, código 25, API 36, SDK mínimo 25, ARM64 y x86_64.
- beta.2 prioriza OpenGL ES 3 y conserva Vulkan como alternativa. Se verificó el arranque normal en el emulador x86_64 API 35 con GPU anfitriona y Vulkan disponible. En beta.1 se observó un fallo de creación de imágenes usando Vulkan en ese emulador. [APIs gráficas en Unity para Android](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/android/getting-started/class-player-settings#rendering)
- `playtest/CAPY-BATTLE-Android-preview-2.0.0-beta.2.aab`. Firma de pruebas y ARM64. Pasó la validación con bundletool. Todos los segmentos de carga de las cinco bibliotecas ARM64 y los archivos ZIP de los APK se comprobaron con alineación de 16 KB.
- Pasaron 77 pruebas PlayMode y 16 EditMode. XML, huellas y metadatos en `playtest/qa-2.0.0-beta.2`. Hay capturas de Android de la actualización, el Taller frutal y la Tómbola en `playtest/visual-2.0.0-beta.2`. Las de arranque nuevo, avatares, primera defensa y cosecha permanecen en `playtest/visual-2.0.0-beta.1`.

## Condiciones de lanzamiento

La candidata se puede distribuir para pruebas locales del juego como invitado. Antes de publicar en Google Play falta generar el AAB con la clave de carga correspondiente, comprobar una sesión prolongada en teléfonos ARM64, completar la ficha de privacidad y correr el canal privado de Play Console. El acceso NOVVIN necesita validar el recorrido real desde el navegador y la app en un entorno privado. Las compras y anuncios necesitan pruebas del proveedor y del inventario antes de activarse. [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756) · [Requisitos de API de Google Play](https://support.google.com/googleplay/android-developer/answer/11926878)
