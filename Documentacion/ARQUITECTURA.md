# Arquitectura

## Idea central

El personaje solo obedece a un `PlayerCommand` por tick (50 por segundo): palanca, giro de cámara y botones. No sabe quién lo envía.

```
Pantalla táctil ─┐
Bot (Fase 3) ────┼─> PlayerCommand ─> LocomotionSimulator ─> CharacterController ─> CharacterView
Red (Fase 4) ────┘                    (reglas, sin Unity)     (colisiones)          (solo dibujo)
```

En línea, el teléfono enviará comandos y no posiciones. El servidor ejecuta las mismas reglas y decide el resultado.

## Módulos

| Carpeta | Responsabilidad | Depende de |
|---|---|---|
| `Scripts/Core` | Reglas, datos, animación y generación de mallas. Sin Unity | nada |
| `Scripts/Gameplay` | Personaje, mapa, cámara, objetos, sonido, calidad | Core |
| `Scripts/UI` | Palanca, botones, HUD | Core, Gameplay |
| `Scripts/App` | Arranque: une las piezas | todos |
| `Scripts/Editor` | Configuración del proyecto y APK | todos |
| `Resources/Mapas`, `Resources/Personajes` | Contenido en JSON | |

## Dónde entra cada fase

| Fase | Qué se agrega | Qué se reutiliza |
|---|---|---|
| 2. Mansión (hecha) | `Resources/Mapas/mansion.json`, zonas, y objetos `hide` (escondite) e `inspect` (rastro) en `MapView` | `MapView`, colisiones, luces |
| 3. Roles (hecha) | `Round` (reglas), `BotBrain` y `NavGraph` en `Core`; `RoundDirector` y `BotDriver` en `Gameplay`; `RoundSession` en `App` | `PlayerAvatar`, `InteractionRules` |
| 4. En línea (hecha) | `Servidor/`; `OnlineLink`, `OnlineMatch` y `VoiceChat` en `Gameplay`; `OnlineScreen` y `VoicePanel` en `UI` | `PlayerCommand`, `LocomotionSimulator` |
| 5. Menús (hecha) | `MainMenu`, `OutfitScreen` (guardarropa y tienda), `ProfileScreen`; reglas en `Core/Progress`, guardado en `ProfileStore` | atuendos y accesorios del JSON, con `precio` y `lugar` |
| 6. Rendimiento | Medición en equipos reales, niveles de detalle | `QualityTuner` |
| 7. APK final | Llave de firma propia y versión sin modo de desarrollo | `BuildAndroid` |

## Fase 2: escondites, zonas e investigación

- **Mapa:** `mansion.json` lo genera `Herramientas/Mapas/mansion.py`. Para cambiar la casa se edita ese archivo y se vuelve a correr; después, `recorrer.py mansion` confirma que todo se alcanza.
- **Zonas:** cada habitación es una zona con nombre. Un objeto con `zone` solo se usa desde ella, así nadie lo alcanza a través de una pared.
- **Escondites:** `HidingRules` decide cuándo se entra y se sale. Mientras tanto el comando se limita a mirar, y el cuerpo no se dibuja ni choca. Cabe un jugador por escondite.
- **Investigación:** `InvestigationState` exige quedarse quieto y cerca. En la Fase 3 el asesino podrá aprovechar ese momento.
- Las tres reglas viven en `Core`: las usarán igual los bots y el servidor.

## Fase 3: ronda y bots

- **`Round`** tiene todas las reglas: reparto de roles, ataque, red, expediente, cronómetro y final. No conoce a Unity ni a la pantalla. En la Fase 4 corre solo en el servidor.
- **`BotBrain`** decide y entrega un `PlayerCommand`, igual que la pantalla táctil. Solo usa lo que ve: aprende quién es el asesino si presencia un ataque, si lo sacan de un escondite o por deducción con el expediente. Apunta con tiempo de reacción y error.
- **Rutas:** `Resources/Rutas/mansion.json` lo genera `Herramientas/Mapas/rutas.py`. Hay que correrlo cada vez que cambie el mapa; una prueba avisa si falta algo.
- **`RoundDirector`** conecta las reglas con los personajes; **`RoundSession`** las conecta con la pantalla del jugador local.
- El ritmo y la dificultad se ajustan en `RoundConfig`. En las simulaciones entre bots, cada bando gana cerca de la mitad de las partidas, que duran unos 2 minutos.
- Los personajes no chocan entre sí, para que nadie bloquee una puerta.

## Fase 4: en línea

- **Servidor** (`Servidor/`): un Worker de Cloudflare llamado `mystery-hunt`, con un Durable Object por sala. Decide movimiento, choques, objetos, roles y resultado. Si se llega al tope diario del plan gratuito, deja de responder hasta el día siguiente; no cobra.
- **Una sola versión de las reglas:** `Servidor/generar.py` traduce `Scripts/Core` a JavaScript y extrae del mapa las paredes, objetos y rutas. Una prueba en cada lado comprueba que ambos calculan lo mismo.
- **Publicación:** automática desde GitHub (`servidor.yml`) con el secreto `CLOUDFLARE_API_TOKEN`. Al terminar, dos teléfonos simulados juegan contra el servidor publicado.
- **El teléfono** (`OnlineLink`, `OnlineMatch`): manda comandos, unos 17 mensajes por segundo; adelanta su propio movimiento y se corrige con el servidor. A los demás los dibuja 0.13 s atrás, entre dos posiciones reales.
- **Contra trampas:** el servidor limita la velocidad, no manda los roles ajenos hasta el final, no dice dónde está quien se escondió y solo revela al autor de un ataque a quien lo vio.
- **Voz** (`VoiceChat`, `VoiceCodec`): 16 kHz a 4 bits, unos 8 KB por segundo y solo mientras se presiona Hablar. El servidor la releva sin guardarla.
- **Reconexión:** el teléfono reintenta 80 segundos. A los 4 segundos un bot ocupa su lugar y se lo devuelve al volver.
- **Pendiente si algún día se abre a desconocidos:** emparejamiento público y chat con filtro. Con salas privadas para la familia no hacen falta.
- Al cambiar mensajes de forma incompatible, subir `NetMessage.Version` y `VERSION` en `Servidor/src/sala.js`.

## Rendimiento

- Personaje: unos 4,600 triángulos sin accesorios. Patio: unos 8,800.
- Mansión: unos 50,000 triángulos en total y 270 grupos de dibujo antes de descartar lo que no se ve; 20 luces sin sombra. Falta medirla en un teléfono.
- La geometría se junta por material y zona; las mallas y los materiales se comparten entre personajes.
- Texturas y sonidos se generan por código.
- `QualityTuner` elige nivel según la memoria y baja la resolución del 3D (no la interfaz) si no llega a 48 FPS.

## Recursos

Modelos, mapa, texturas y sonidos son originales de este proyecto. Tipografía: Bricolage Grotesque, licencia SIL OFL 1.1 (incluida en `Resources/Fonts`).
