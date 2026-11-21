# CAPY-BATTLE 2.0.0-beta.1

Fecha de la candidata. 21 de noviembre de 2026. Proyecto `unity_project`, escena `ThermalGrove`, Unity 6000.3.29f1.

| Función | Estado de la candidata | Evidencia |
| --- | --- | --- |
| Arranque y marca | Verificado en Unity | Presentación oficial NOVVIN, portada CAPY-BATTLE de Neon, acceso y refugio. |
| Invitado | Verificado | Un ID aleatorio se conserva entre sesiones y al cambiar de nombre o avatar. Un perfil nuevo elige acceso y recibe al Arquero. Un perfil previo continúa desde su partida. |
| Guardado Windows | Verificado en ejecutable | Se importó un guardado 1.7.5 desde el registro y se confirmó el ID y los saldos al reabrir. La partida anterior quedó intacta. Hay rutas distintas para el ejecutable y Play en el Editor. |
| Guardado Android | Implementado y cubierto por pruebas de guardado | El nombre de aplicación cambió manteniendo `com.capymergedefense.game`. |
| Perfil y avatares | Verificado en Unity | Perfil con nivel y EXP. Avatares de mascotas con estado de desbloqueo. Las formas superiores exigen evolucionar la mascota y la selección persiste. |
| Campaña y actividades | Verificado mediante pruebas automatizadas | Victoria y derrota, guardado de campaña, rutas, oleadas, fusión, formación, Reina, Pulso, inventario, Tómbola, Huerto, Cosecha y entrenamiento. |
| NOVVIN | Parcial. Servidor y consentimiento web local | Canje PKCE, permisos de perfil, credenciales exclusivas del juego, rotación, revocación y conflicto de vinculación ensayados con cuentas sintéticas. Falta activar un entorno de pruebas y completar el cliente móvil y Windows con el almacenamiento seguro, recuperación de sesión y resolución de conflicto. |
| Compras y anuncios | Pendientes de entorno de pruebas | Mercado y Recarga presentan el catálogo y los canjes locales. Los pagos reales y anuncios remunerados necesitan sus proveedores, productos y pruebas privadas. |

El registro de Windows solo se consulta para importar la partida anterior, cuando el perfil CAPY-BATTLE todavía no existe. Los guardados se validan antes de migrarlos. El checksum detecta corrupción local. Las compras y cuentas requieren validación en servidor. [Ubicación de PlayerPrefs en Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html)

## Compilaciones y pruebas

- `playtest/CAPY-BATTLE-Windows-2.0.0-beta.1.zip`. Ejecutable x64 probado en Windows con Direct3D 11.
- `playtest/CAPY-BATTLE-Android-2.0.0-beta.1.apk`. Firma de pruebas, código 24, API 36, SDK mínimo 25, ARM64 y x86_64.
- `playtest/CAPY-BATTLE-Android-preview-2.0.0-beta.1.aab`. Firma de pruebas y ARM64. Validado con bundletool. El APK y el APK ARM64 derivado del AAB pasaron la alineación de 16 KB.
- Pasaron 77 pruebas PlayMode y 15 EditMode. Se guardaron capturas de arranque, acceso, formación inicial, avatares, cosecha y recarga en `playtest/visual-2.0.0-beta.1`. XML de pruebas, huellas y metadatos en `playtest/qa-2.0.0-beta.1`.

## Condiciones de lanzamiento

La candidata se puede distribuir para pruebas locales del juego como invitado. Antes de publicar en Google Play falta generar el AAB con la clave de carga correspondiente, comprobar una sesión prolongada en teléfonos ARM64, completar la ficha de privacidad y correr el canal privado de Play Console. El acceso NOVVIN necesita validar el recorrido real desde el navegador y la app en un entorno privado. Las compras y anuncios necesitan pruebas del proveedor y del inventario antes de activarse. [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756) · [Requisitos de API de Google Play](https://support.google.com/googleplay/android-developer/answer/11926878)
