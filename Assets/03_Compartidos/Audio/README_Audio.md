# Audio — Alas de Gloria

Hay 39 audios incorporados (5 músicas y 34 efectos/ambientes) organizados por su uso.
`CatalogoAudio.json` guarda la ruta exacta, autor, licencia, adaptación, duración,
GUID y SHA-256 de cada archivo. Los efectos proceden de Kenney u OpenGameArt;
la alarma de cabina es original del proyecto. La música de créditos es una mezcla
suave de «Himno a Quiñones», de la banda de la FAP, digitalizada por Vinilos Militares del Perú.

## Dónde encontrar cada sonido

- `01_Interfaces/MenuPrincipal/Audio/Musica`: música del menú.
- `01_Interfaces/MenuPrincipal/Audio/SFX`: hover, clic, confirmar, volver, iniciar y puertas del hangar.
- `01_Interfaces/Pausa/Audio/SFX`: abrir y cerrar pausa.
- `01_Interfaces/NivelCompletado/Audio`: victoria.
- `01_Interfaces/NivelFallido/Audio`: derrota.
- `01_Interfaces/IntroduccionNarrativa/Audio/Musica`: introducción.
- `01_Interfaces/Creditos/Audio/Musica`: créditos.
- `03_Compartidos/Jugador/Audio`: motor, variantes de vuelo, disparo, impacto,
  aviso de combustible, aterrizaje y explosión del jugador.
- `03_Compartidos/Enemigos/Audio`: disparos de enemigo/torreta y explosión.
- `03_Compartidos/Audio/SFX`: recoger combustible, impacto de bala, choque, impulso e inversión/restauración de gravedad.
- `03_Compartidos/Audio/Musica`: música para combate.
- `02_Niveles/Nivel_01/Audio`: música provisional del tutorial y ambiente de viento.

Las rutas anteriores parten de `Assets/`. Los efectos están en WAV PCM16 mono
a 44.1 kHz. Las puertas y las seis muestras bélicas aprobadas usan picos a -6 dBFS;
los demás efectos conservan su mezcla anterior. La música está en OGG Vorbis estéreo, con
importación en streaming. Los archivos originales descargados y herramientas
de preparación temporal están en `Temp/` o `Builds/` y no se suben a Git.

## Qué ya está conectado

Los niveles 1–9 y las escenas de pruebas tienen un objeto **AudioNivel**, con `AudioDeNivel`:

- Música y viento en fuentes independientes, con volúmenes iniciales bajos.
- Música tranquila en niveles 1–5 y `MUS_Combate` en niveles 6–9.
- Efecto mecánico de maniobra al invertir y restaurar gravedad, una vez por cambio real de estado.
- Disparo del jugador, del enemigo volador y de la torreta.
- Impactos de daño válido, respetando el contador y la invulnerabilidad existentes.
- Recogida de combustible y destrucción de enemigos.
- Aviso al bajar de 2 unidades de combustible; no avisa en el tutorial sin consumo.
- Jingle de victoria/derrota; detiene música y ambiente al terminar.

El motor está asignado al prefab compartido `AvionRoot` y al
avión de `PruebasAvion`, con volumen 0.35. `ControlDeNave` conserva el encendido
y apagado al pulsar/soltar aceleración o elevación. El generador de la escena
de pruebas también asigna estos sonidos al volver a crearla.

## Menú, selector y créditos

En `01_Interfaces/MenuPrincipal/Prefabs/AudioMenu.prefab` hay un prefab con
`AudioDeMenu` y los clips asignados. La escena `MenuPrincipal.unity` ya incluye
su controlador, música, un AudioListener en la cámara y sonido de hover/clic
en sus cinco controles. `MenuHoverUI` conserva el comportamiento visual y añade
audio; las acciones de navegación siguen siendo responsabilidad de interfaces.
El selector tiene su propio controlador con la música del menú y sus once controles
enlazados. Créditos utiliza `MUS_Creditos` y el botón Volver; el controlador antiguo
inactivo se conserva deshabilitado para evitar duplicados.

En las tres escenas, `HangarDoorTransition.audioMenu` apunta al controlador de audio:
`AbrirHangar` se emite al comenzar la apertura y `CerrarHangar` al iniciar el cierre.
Los WAV duran 1.2 s y 0.85 s respectivamente, conforme a las animaciones actuales.
El selector conserva su transición desactivada; sus botones no quedan bloqueados
por esa referencia antigua ni emiten puertas que no se estén moviendo.
`volumenPuertas` permite ajustar estos efectos sin cambiar el volumen de los botones.
El generador `CrearMenuPrincipal` también conserva los enlaces de sus controles.

1. En escenas nuevas, arrastrar **AudioMenu**. La música empieza sola. No añadir
   otra instancia al menú actual, que ya tiene una.
2. En `Button > On Click()`, arrastrar ese objeto y elegir
   `AudioDeMenu.Click`, `Confirmar`, `Volver` o `Iniciar`, según el botón.
3. Para hover, añadir un `EventTrigger` con `Pointer Enter` y llamar a
   `AudioDeMenu.Hover`. La selección con teclado puede usar el evento `Select`.
4. `AbrirPausa` y `CerrarPausa` quedan disponibles para la pantalla de pausa.
5. La música de créditos ya está conectada; la introducción sigue disponible para asignar.

Los sonidos de clic deben reproducirse antes de destruir/cambiar la escena;
la transición de pantalla debe permitir que termine el efecto si se desea oírlo
completo. El prefab no crea transiciones ni cambia escenas. Los cinco controles
actuales usan `MenuHoverUI.SetAudio` y ya están enlazados; no añadirles un segundo
EventTrigger/OnClick para el mismo efecto, porque se duplicaría el sonido.

## Variantes y efectos aún sin disparador

Encendido, acelerar, desacelerar, apagado y despegue son variantes diseñadas del
mismo bucle de hélice, con cambios de tono y envolventes; no son grabaciones
independientes de esas maniobras. Jugador, enemigo y torreta usan la misma muestra
aprobada de ametralladora pesada; el impulso se diseñó con viento.

Las variantes de motor, aterrizaje, explosión del jugador, impacto de bala,
choque adicional, ráfaga e impulso están disponibles en las carpetas, sin
inventar eventos nuevos ni activar mecánicas que todavía no existen. El motor
continuo, el daño y el resto de eventos enumerados arriba sí están enlazados.
La selección requiere una escucha en Play Mode para ajustar la mezcla al gusto.

## Muestras bélicas aprobadas — 13 de diciembre de 2026

Se instalaron exactamente los WAV aprobados, conservando los nombres y GUID de
los clips existentes. No hace falta reasignarlos en cada escena y el catálogo
sigue teniendo 39 archivos:

- Gasolina: golpe metálico, vertido breve y cierre de tapa en `SFX_Combustible_Recoger`.
- Choque: crujido de fuselaje en `SFX_Avion_Impacto`, respetando invulnerabilidad.
- Combustible bajo: dos pitidos de cabina en `SFX_Avion_CombustibleBajo`.
- Disparos: ametralladora pesada en jugador, enemigo y torreta.
- Destrucción: explosión grave con restos metálicos en `SFX_Enemigo_Explosion`.
- Gravedad: la misma maniobra mecánica aprobada en invertir y restaurar.

Las seis muestras ocupan nueve clips compartidos por los niveles y escenas de
pruebas. Son diseños sonoros; no grabaciones de aeronaves militares reales.
Los botones, músicas de menú/niveles y puertas del hangar conservan sus archivos anteriores.
La música de créditos se actualizó por separado según la elección posterior del usuario.

## Créditos — Himno a Quiñones, mezcla suave

`MUS_Creditos.ogg` usa el fragmento 05:30–07:33 de «Mi Perú - Fuerza Aérea Vol. 1»,
interpretado por la Banda Sinfónica de la Fuerza Aérea del Perú y digitalizado por
Vinilos Militares del Perú. Se conserva el nombre, GUID e importación en streaming,
por lo que el controlador activo de Créditos mantiene su referencia y volumen 0.2.

La mezcla reduce el tempo un 6% sin cambiar la altura de las notas, suaviza los
agudos, aplica limpieza y compresión ligeras, añade reverberación sutil y fundidos
de entrada/salida de 2.4/4 s. Es una mezcla de la grabación existente; conserva su
instrumentación y melodía. Dura aproximadamente 130 s y se reproduce en bucle.
El nivel medido del OGG es -18.11 LUFS, con pico real -2.77 dBTP, sin saturación.

La música anterior se puede recuperar desde Git. La fuente, el WAV de trabajo y
una muestra MP3 de 30 s están en `Builds/AudioCreditos_20261213`, fuera de Assets.

## Créditos y licencias

Incluir el contenido de **CREDITOS_AUDIO.txt** en los créditos o documentación
que se distribuya con el juego. El motor, la introducción y los disparos usan
licencias **CC BY**, que requieren atribución. Las demás fuentes externas de efectos son
CC0 y la alarma es original del proyecto. Para la grabación de «Himno a Quiñones»
no se ha verificado una licencia abierta; su procedencia se registra en
`Licencias/Himno_Quinones_Fuente.txt`. El catálogo identifica cada caso,
las mezclas de varias fuentes y los cambios realizados.

`propulsor.mp3` era del proyecto y se conserva como respaldo. Su procedencia
no está documentada por esta incorporación.

## Verificación

`Tests/Audio/VerificarAudio.ps1` importa una copia aislada en `Builds/AudioValidation`,
sin abrir el proyecto original. `-Modo Componentes` comprueba los controladores y
los 39 AudioClips. `-Modo Escenas` ejecuta Play Mode sobre menú, selector, créditos,
niveles 1–9 y la prueba de segunda oportunidad; verifica reproducción, transiciones,
eventos y recargas. Se usa el editor declarado o se puede pasar `-UnityEditorPath`.
Las pruebas de escenas silencian la salida del equipo y guardan su informe en
`audio-scenes-result.json`; los diagnósticos del editor se registran aparte de los
errores del juego. No sustituyen una escucha para ajustar la mezcla al gusto.

## Inicio peruano y ajustes de sonido — 15–16 de diciembre de 2026

El menú principal, selector y configuración usan **«Marcha Misión Cumplida»**
(tramo 08:52–12:47 de «Mi Perú - Fuerza Aérea Vol. 1», Banda Sinfónica de la FAP),
conservando el nombre y GUID de `MUS_Menu_Principal` y manteniéndola distinta de
«Himno a Quiñones», que queda exclusiva para Créditos. La procedencia se registra
junto a créditos; no se le atribuye una licencia abierta nueva.

Las agujas Aguja_Musica y Aguja_Efectos de Configuración controlan valores
independientes de 0 a 1 y los guardan en PlayerPrefs (Audio.Musica y Audio.Efectos).
El valor es un multiplicador de la mezcla original de cada fuente; cero silencia
y subirlo restaura el volumen. Afecta fuentes existentes y escenas nuevas,
incluyendo motor, viento, efectos de cabina y botones. Se usa tiempo sin escala
para que los cambios funcionen mientras el juego está pausado.

Configuración tiene su propia música para previsualizar el ajuste al entrar
desde el menú. Si ya hay música de otra escena sonando, evita iniciar otra pista.
La aguja de brillo conserva su comportamiento anterior.

El recorrido Play Mode comprueba las agujas reales, separación de canales,
silencio, recuperación desde cero, persistencia y volumen al cambiar de escena.
Restaura las preferencias existentes al terminar, incluso al fallar una aserción.
