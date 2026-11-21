# Requisitos Funcionales (FR) — Capy Merge Defense

Cada requisito cuenta con un identificador único (`RF-XXX`) y un criterio de aceptación verificable en Unity Editor, pruebas automatizadas o compilaciones Windows/Android.

---

## 1. Inicio, Identidad de Marca y Carga
- **RF-001 (Apertura Corporativa Novvin):** Al iniciar la aplicación, se muestra el logotipo oficial intacto de **Novvin** con transición animada, subtítulo de estudio y cortinilla sonora.  
  *Aceptación:* El logo aparece sin recortes ni deformaciones, dura ~2 segundos y transiciona automáticamente a la carga.
- **RF-002 (Pantalla de Carga Progresiva):** Antes de entrar al Lobby se muestra la ilustración de bienvenida con barra de progreso real vinculada a la precarga de spritesheets y recursos de audio.  
  *Aceptación:* La barra avanza suavemente hasta 100% y abre el Lobby sin pantallas negras ni bloqueos.

## 2. Lobby Vivo y Navegación
- **RF-003 (Lobby Modular Animado):** El Refugio de Aguas de Junco se compone de capas independientes: terreno, agua/cascada animada con shader, ramas/pastitos/flores con viento en GPU, faroles con parpadeo y partículas reales de vapor, hojas y luciérnagas.  
  *Aceptación:* Sin entrada del usuario, se observan movimientos naturales independientes en agua, vegetación, luz y partículas.
- **RF-004 (Capibaras Autónomas Interactivas en el Lobby):** Al menos 3 capibaras habitan el refugio con máquina de estados autónoma (**caminar con ciclo real de patas**, **dormir con respiración y Zzz**, **juguetear con salto/giro**, **reposo con parpadeo**). Tocar a una capibara dispara una reacción alegre con sonido y partículas.  
  *Aceptación:* Durante 30 segundos en el lobby, cada capibara cambia entre estados con fotogramas reales y responde al toque.
- **RF-005 (Navegación Principal Coherente):** El lobby ofrece barra superior de recursos (`Oro`, `Gemas`, `Ajustes`), acceso al `Cofre Offline`, botón principal de `Defender`, acceso a `Modos` y barra inferior (`Modos/Mapa`, `Equipo/Colección`, `Festival`, `Tienda`).  
  *Aceptación:* Todos los botones visibles responden con estado presionado, sonido y abren una pantalla funcional; no existen botones muertos.

## 3. Personajes y Animación Cuadro por Cuadro Real
- **RF-006 (Catálogo de 8 Clases Capibara):** Se mantienen y visualizan las 8 unidades definidas en `data/units_catalog.json` con siluetas, roles, estadísticas y rarezas diferenciadas.  
  *Aceptación:* Cada unidad carga su sprite sheet cuadro por cuadro, retrato de carta, coste/rareza y comportamiento de combate único.
- **RF-007 (Animación Real del Arquero y Clases):** Cada clase reproduce secuencias cuadro por cuadro reales para `Idle`, `Attack`/`Skill`, `Hit` y `Victory` (y `Walk` cuando aplica). En particular, `capi_archer` ejecuta la secuencia completa: tomar flecha del carcaj → colocarla → tensar el arco → disparar (sincronizado con el proyectil) → recuperar postura.  
  *Aceptación:* Al inspeccionar los sprite sheets y la ejecución en tiempo real, los fotogramas presentan cambios reales de postura y extremidades, no traslaciones ni deformaciones de una imagen fija.
- **RF-008 (Indicadores de Rango, Rareza y Sinergia):** Cada unidad desplegada muestra su marco/aura de rareza, estrellas de rango (`1` a `6`), círculo de alcance al seleccionarla y vínculo visual cuando recibe el buff del `Tótem de Viento`.  
  *Aceptación:* El rango y la sinergia son legibles a simple vista en pantalla móvil vertical.

## 4. Enemigos y Jefes
- **RF-009 (Arquetipos de Enemigos Animados):** Existen al menos 6 enemigos regulares (`Bandit`, `Scout`, `Tank`, `Flyer`, `Slinger`, `Elite`) con ciclos de locomoción cuadro por cuadro, respuesta de daño (*hit flash* + números flotantes) y efecto de muerte.  
  *Aceptación:* Ningún enemigo se desplaza como una imagen congelada; todos muestran barra de vida, estado (hielo/aturdimiento) y muerte clara.
- **RF-010 (Jefes con Entrada, Fases y Telegrafiado):** Los jefes (como la **Reina del Fango** y los jefes de **Boss Rush**) tienen banner y retrato de entrada, barra de vida dedicada con marca de fase, transición a fase de furia al 50% de HP (animación de rugido + *screen shake*) y ataques especiales telegrafiados antes de impactar.  
  *Aceptación:* Antes de ejecutar un ataque especial de jefe, aparece una señal visual y sonora de advertencia con margen para reaccionar con el Pulso Termal.

## 5. Modos de Juego
- **RF-011 (Modo Campaña):** 10 oleadas en recorrido perimetral con tablero `3×4` de fusión, Pulso Termal apuntable, jefe final en oleada 10 y desbloqueo de capítulos con recompensa de gemas, oro y fragmentos.  
  *Aceptación:* Completar la oleada 10 avanza el capítulo y persiste la recompensa.
- **RF-012 (Modo Oleada — Asalto Frontal con Cartas y Opción de IA):** Nuevo modo jugable donde los enemigos avanzan **de frente (de arriba hacia abajo por carriles frontales)** hacia la muralla del cristal inferior. En la zona inferior se muestra una **mano de 4 cartas seleccionables + 1 carta siguiente** con retrato, rareza y coste de maná. El jugador puede seleccionar/arrastrar cualquier carta a cualquier casilla (o sobre una unidad igual para fusionarla), barajar mano, o activar/desactivar el **Comandante IA** que selecciona cartas, despliega en carriles amenazados, fusiona y lanza Pulso Termal automáticamente.  
  *Aceptación:* El modo se juega de principio a fin tanto en control manual de cartas como con IA activa, permitiendo alternar en cualquier momento sin errores.
- **RF-013 (Modo Horda Infinita):** Oleadas crecientes con jefe cada 5 oleadas y registro de récord personal persistente.  
  *Aceptación:* Al finalizar una partida con nuevo récord se actualiza el perfil y se celebra en la pantalla de resultado.
- **RF-014 (Modo Dos Torres y Coop. Local):** Defensa de dos rutas paralelas con 5 vidas por torre; en Coop. Local el J2 dispone del botón/atajo de apoyo táctico.  
  *Aceptación:* Ambas torres descuentan daño independientemente y perder cualquiera termina la partida.
- **RF-015 (Modo Asalto de Jefes — Boss Rush):** Secuencia de 3 oleadas de jefes escalados con fases y ataques telegrafiados que otorgan recompensas de fragmentos y oro al vencerlos.  
  *Aceptación:* El modo inicia, escala los 3 encuentros de jefe y entrega recompensas al completar o caer.
- **RF-016 (Festival y Reto Diario de la Crecida):** Misión diaria de fusiones (reinicio UTC) + reto rápido de 4 oleadas con premio diario único.  
  *Aceptación:* Las recompensas solo pueden cobrarse una vez por día UTC y se reflejan en el saldo.

## 6. Progresión, Colección, Gacha y Guardado
- **RF-017 (Equipo y Colección / Bestiario):** Pantalla con pestañas para **Equipo** (subir nivel 1–100 con oro + fragmentos), **Colección** (ficha ilustrada de cada capibara con rol, rareza, habilidad y animación en vivo) y **Santuario (Gacha)** con tasas `65% / 25% / 8.5% / 1.5%`, pity garantizado a 30 y revelación visual de cartas.  
  *Aceptación:* Todas las pestañas muestran datos reales del perfil y persisten al reiniciar el juego.
- **RF-018 (Cofre Offline de 8 Horas):** Acumula oro proporcional al capítulo hasta un máximo de 8 horas y se cobra desde el lobby con feedback visual y sonoro.  
  *Aceptación:* El cálculo respeta el límite de `28800` segundos y actualiza el oro guardado.
- **RF-019 (Guardado Seguro con Respaldo):** Persistencia local con checksum SHA-256 y respaldo automático contra corrupción.  
  *Aceptación:* Corromper la clave principal recupera automáticamente el respaldo válido.

## 7. Sonido, Configuración, Publicidad y Tienda
- **RF-020 (Sistema de Audio con AudioMixer):** Música diferenciada (Lobby, Batalla, Jefe), sonido ambiental por escenario (río/bosque/pantano) y SFX vinculados a cada acción de UI y combate, gestionados por `AudioMixer` (`Master`, `Música`, `SFX`, `Ambiente`).  
  *Aceptación:* Cada acción relevante dispara su sonido correspondiente y los controles de volumen en Ajustes modifican cada canal en tiempo real.
- **RF-021 (Configuración Completa):** Panel de Ajustes con controles de volumen por categoría, silencio rápido, calidad visual (Estándar / Ahorro batería), créditos de marca Novvin y acceso a información de privacidad.  
  *Aceptación:* Las preferencias se guardan y aplican inmediatamente.
- **RF-022 (Publicidad Voluntaria Honesta):** Espacios dedicados para recompensas voluntarias (Cofre ×2 y Revivir) que verifican el estado real del SDK de Unity Ads antes de habilitarse. Si el SDK no está instalado/configurado, informan con transparencia que no hay anuncios disponibles y nunca simulan reproducciones ni otorgan premios falsos.  
  *Aceptación:* Nunca interrumpe partidas y nunca simula un anuncio inexistente.
- **RF-023 (Tienda de Catálogo y Preparación IAP):** Muestra los 5 productos de `data/shop_and_gacha.json` con diseño comercial de tarjetas y botón de estado claro (`Próximamente / Requiere Google Play Billing activo`), sin ejecutar cobros falsos ni desbloquear compras sin autorización de tienda.  
  *Aceptación:* Las tarjetas son legibles, coherentes con el catálogo y seguras para revisión de Play Console.


## 9. Ecosistema de Progresión a Largo Plazo y Retención (Actualización 1.4 – 1.5+)

- **RF-024 (Evolución de Cartas en 4 Etapas):** Cada combatiente evoluciona de *Etapa I (Básico)* a *Etapa II (Capa/Manto)*, *Etapa III (Sombrero/Corona)* y *Etapa IV (Supercapibara Ascendido)* consumiendo nivel, fragmentos, oro y *Esencias de Evolución*, con reproducción cuadro por cuadro dedicada (`CapyStory/Evolutions/<id>_evo<2..4>`) y mejoras reales en combate.
  *Aceptación:* Evolucionar persiste en el guardado con checksum, cambia visualmente el sprite/aura en Colección y batalla e incrementa daño/cadencia/alcance.
- **RF-025 (Modalidades Diversas y Minijuegos):** El ecosistema integra Campaña multi-región, Oleada de Cartas + IA, Dos Torres, Horda, Asalto de Jefes, Coop. Local, Contrarreloj, Biomas estacionales, **Duelo de Liga PvP** (envío de presión al rival y escalera de Trofeos), **Asedio Solar** (3 barricadas + orbes solares tocables) y **Huerto** (*Taller frutal*, *Tómbola*, *Rescate de luciérnagas*).
  *Aceptación:* Cada modalidad presenta objetivo, HUD y reglas propias verificadas por pruebas PlayMode.
- **RF-026 (Progresión de 300+ Niveles, Árbol de Maestría y Reliquias):** La curva de dificultad escala en 4 segmentos polinómicos hasta 320+ niveles (40 regiones con 1–3★), acompañada por **6 Talentos de Maestría permanentes** (niveles `0–25` con sumidero polinómico de oro) y **4 Reliquias del Santuario** desbloqueadas por estrellas acumuladas (`12★`, `30★`, `60★`, `100★`).
  *Aceptación:* La dificultad crece de forma monótona después del capítulo 30 sin techo artificial, y los talentos/reliquias aplican bonos reales en combate y economía.
- **RF-027 (Metajuego, Retención Semanal y Skins):** Incluye **Casa de las Termas** con decoración y Panda Rojo, **3 paisajes de inicio**, **Perfil con código de visita**, **Ruta de 7 días**, **Expedición semanal**, **Pase del Santuario (10 niveles)** y **4 Skins desbloqueables**.
  *Aceptación:* Todas las recompensas son idempotentes por día/semana y persisten en disco.
- **RF-028 (Recarga Progresiva de 6 Niveles):** La pantalla de recarga de gemas ordena 6 paquetes desde un puñado inicial (`60 gemas`) hasta cofres animados (`2.100` y `5.500 gemas`) con bono de primera compra y estado honesto de Google Play Billing.
  *Aceptación:* Los 6 niveles se visualizan sin solapamiento dentro del viewport con scroll.

## 10. Auditoría jugable 1.6

| Requisito | Regla de negocio | Criterio de aceptación |
|---|---|---|
| RF-029 · Nivel y progreso | Inicio muestra la etapa actual. El mapa distingue superado, disponible y bloqueado, y anticipa oleadas, amenazas y premios. Solo una primera victoria adelanta el progreso y concede su premio. | Con un perfil nuevo se abre 1-01, 1-02 se desbloquea tras ganar y repetir 1-01 conserva el máximo de estrellas sin replicar el premio de primera victoria. |
| RF-030 · Arquero | El disparo recorre preparación, lanzamiento, vuelo, impacto y recuperación con reloj de combate. El daño se asigna a la instancia de vida que recibió la flecha. | Antes del impacto el enemigo conserva su vida. La flecha atraviesa el tablero desde el arco y el disparo no afecta a una vida reutilizada por el pool. |
| RF-031 · Mascotas | La cabaña y el perfil acceden al jardín. Las fichas muestran estadísticas, apariencias, requisitos de obtención y costos de alimentación y evolución. | Abrir una ficha desde la cabaña, confirmar una acción permitida, verificar el descuento y la mejora persistida, y cerrar de vuelta en la cabaña. Una mascota bloqueada mantiene sus requisitos visibles. |
| RF-032 · Economía, inventario y skins | El aspecto lunar se obtiene una vez por 180 gemas existentes y se equipa por separado. Es cosmético. Los cofres y el historial se actualizan al completar sus acciones. | Con 200 gemas, comprar deja 20. Equipar cambia el atlas del Arquero en combate y persiste. Con saldo insuficiente la acción no puede cobrar. Recargas conserva una sola selección y no otorga gemas. |
| RF-033 · Tómbola | Un giro diario UTC ofrece seis sectores equiprobables. El giro de precisión cuesta una semilla al resolver el premio. | La aguja termina en el premio registrado. El giro diario no consume semillas, actualiza el inventario y no se repone al reiniciar el mismo día. |
| RF-034 · Luciérnagas y desafío | Luciérnagas exige capturar blancos visibles en 35 segundos y aumenta el objetivo al ganar. Desafío del puente rota una regla cada día UTC y ofrece un cofre en su primera victoria. | Ganar el primer rescate acredita su premio y abre el nivel siguiente. Vencer cuatro oleadas del puente concede un cofre, que entrega 12 frutas, una semilla y dos fragmentos al abrirlo una vez. |
| RF-035 · Guardado | El formato 13 incorpora inventario local, aspecto equipado, giros, progreso de rescate y día premiado. | Leer perfiles anteriores conserva sus saldos y avances. El estado nuevo se recupera con el checksum local y su respaldo. |

## 11. Huerto, HUD y campaña 1.7

| Requisito | Criterio de aceptación |
|---|---|
| RF-036 · Huerto interactivo | Inicio abre el jardín, el jardín abre las fichas y los minijuegos, y X vuelve al contexto anterior. Completar el paseo hasta regresar a casa acredita ocho frutas y una semilla una vez por día. |
| RF-037 · Taller y tómbola | Taller enseña la primera cadena antes de iniciar el reloj. La rueda frena hasta el sector premiado y el selector de premio muestra el ingreso real en el inventario. |
| RF-038 · Campaña y primer equipo | Una partida nueva comienza con el Arquero como único combatiente disponible y desbloquea Piromante al alcanzar 1-02. Una región bloqueada se puede ver y no se puede iniciar. Las cuentas previas conservan el equipo. |
| RF-039 · Cofres y pausa | Cofre muestra tasa, monto acumulado, premio diario y cels de apertura. Al confirmar el cobro se registra el saldo al guardado. La X de pausa reanuda la simulación. |
