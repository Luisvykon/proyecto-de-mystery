# Mystery Hunt

Juego 3D de misterio para Android. Unity 6.3 LTS (6000.3.30f1), C#, URP.

**Estado: Fases 1 y 2 probadas por Luis en su teléfono el 28 de diciembre de 2026. Fase 3 probada en su teléfono el mismo día: funciona con cada rol, a 47-58 FPS. Luis dio paso a la Fase 5 el 31 de diciembre de 2026. Fase 5 escrita, falta probarla en su teléfono.**

- Fase 1: personaje, cámara en tercera persona, controles táctiles y patio de entrenamiento.
- Fase 2: mansión abandonada de dos pisos, con 12 habitaciones y dos pasillos, jardín, 14 escondites y 11 rastros en 7 zonas de investigación.
- Fase 3: partidas con 7 bots, roles secretos (asesino, sheriff e inocentes), cronómetro de 3 a 5 minutos, victoria y derrota, y modo espectador.
- Fase 4: partidas en línea para la familia, con sala privada por código, voz con el botón Hablar, reconexión y servidor propio en el plan gratuito de Cloudflare.

- Fase 5: menú con el personaje en 3D, perfil con nivel y estadísticas, guardarropa, tienda, tres misiones al día y 16 logros.

En el menú se elige cómo jugar. El botón **Mapas** regresa a esa pantalla.

## Qué está probado y qué no

| Parte | Estado |
|---|---|
| Reglas de movimiento, salto, resistencia, animación, mallas 3D, órbita de cámara y metas (`Scripts/Core`) | Ejecutadas y probadas fuera de Unity, traduciendo el mismo código C# a TypeScript |
| Mapa: aparición, puerta, escalera, cajas, pasillo y las 4 pistas alcanzables | Recorrido completo simulado |
| Reglas de escondites, zonas, investigación y metas | Pruebas automáticas ejecutadas en C# |
| Mansión: todas las zonas, puertas, escondites, interruptores y rastros se alcanzan | Recorrido simulado con el tamaño real del personaje (`Herramientas/Mapas/recorrer.py`) |
| Capa de Unity (`Gameplay`, `UI`, `App`, `Editor`) | Compila contra las librerías de Unity 6000.3.30f1 (**Actions > Revisar código**). Compilada completa por Unity y empaquetada en el APK. |
| Reglas de la ronda: roles, ataque, red, cronómetro y final | Pruebas automáticas en C# |
| Bots: recorren la casa, investigan, se esconden, huyen y terminan la partida | Más de 200 partidas simuladas con las paredes, puertas y escaleras del mapa, traduciendo el mismo código C# a JavaScript |
| APK en un teléfono real | Fases 1 y 2: funcionan, según la prueba de Luis. Fase 3: funciona con cada rol. Fase 4: Luis pidió avanzar, sin detallar la prueba. Fase 5: **sin probar todavía** |
| Monedas, niveles, misiones, logros y compras (`Core/Progress.cs`) | Pruebas automáticas en C# |
| Servidor en línea | Probado en internet en cada publicación: crea sala, mueve jugadores, releva voz (**Actions > Publicar servidor**) |

## Opción A: APK desde GitHub, sin dejar Unity abierto en tu computadora

Se necesita una computadora una sola vez, para obtener la licencia gratuita.

1. Instala Unity Hub, inicia sesión y ve a **Preferences > Licenses > Add > Get a free personal license**.
2. Busca el archivo `Unity_lic.ulf`. En Windows está en `C:\ProgramData\Unity\` (carpeta oculta).
3. Crea un repositorio y sube el contenido de esta carpeta, incluida la carpeta oculta `.github`.
4. En el repositorio: **Settings > Secrets and variables > Actions**. Crea tres secretos:
   - `UNITY_LICENSE`: todo el contenido del archivo `.ulf`
   - `UNITY_EMAIL`: correo de tu cuenta de Unity
   - `UNITY_PASSWORD`: contraseña de tu cuenta de Unity
5. Cierra sesión en Unity Hub para liberar la licencia.
6. **Actions > Probar y generar APK > Run workflow**. Al terminar, descarga `MysteryHunt-APK`.

Escribe los secretos solo en esa pantalla de GitHub. No los pongas en archivos ni en un chat.

## Opción B: en tu computadora

1. En Unity Hub instala **6000.3.30f1** con **Android Build Support** (incluye SDK, NDK y OpenJDK).
2. **Add > Add project from disk** y elige esta carpeta.
3. Al abrir, el proyecto se configura solo: URP, materiales, escena y ajustes de Android.
   Si Unity pregunta por el nuevo sistema de entrada, acepta y deja que reinicie.
4. Presiona **Play**. Teclado: WASD, Mayús para correr, Espacio, E para usar, C para celebrar. La cámara gira arrastrando con el ratón.
5. Menú **Mystery Hunt > Generar APK de prueba**. Queda en `build/Android/MysteryHunt.apk`.

Después de abrirlo por primera vez, incluye en Git los archivos `.meta` y las carpetas que Unity crea en `Assets` y `ProjectSettings`.

## Instalar en el teléfono

Android 8.0 o posterior. Abre el APK y permite instalar desde esa fuente. Los APK de prueba se firman con una llave temporal: si un APK nuevo no se instala encima del anterior, desinstala primero el viejo. La firma definitiva se crea en la Fase 7.

## Qué revisar en el teléfono para cerrar la Fase 1

- [ ] Caminar, correr hasta agotar la barra, saltar y celebrar
- [ ] Mover la palanca y girar la cámara al mismo tiempo
- [ ] La cámara se acerca en el pasillo y dentro de la caseta, sin atravesar muros
- [ ] Abrir y cerrar la puerta, encender la luz y recoger las 4 pistas
- [ ] FPS (arriba a la derecha) en un equipo modesto durante 5 minutos
- [ ] Recibir una llamada o cambiar de app y volver: el personaje no se queda caminando

## Qué revisar en el teléfono para cerrar la Fase 2

- [ ] Elegir la mansión, entrar y recorrer los dos pisos; subir y bajar la escalera
- [ ] Abrir puertas en los dos sentidos y encontrar el librero que se mueve
- [ ] Ocultarse, mirar alrededor y salir en varios escondites
- [ ] Investigar: la barra avanza quieto y se cancela al caminar; la nota alcanza a leerse
- [ ] La cámara no atraviesa muros en los pasillos ni en la escalera
- [ ] FPS en la mansión durante 5 minutos
- [ ] Volver con **Mapas** y entrar al patio: debe seguir igual

## Cómo se juega la Fase 3

- **Asesino:** elimina a todos antes de que acabe el tiempo. No puede esconderse, pero revisa los escondites. Puede fingir que investiga.
- **Sheriff:** tiene la única red. Si atrapa al asesino, gana su equipo. Si atrapa a un inocente, pierde la placa y la red queda en el piso.
- **Inocentes:** investigan rastros. Con 10 completan el expediente, que avisa a todos en qué cuarto está el asesino cada 18 segundos. También pueden recoger la red.
- Si se acaba el tiempo, ganan los inocentes. Quien cae sigue la partida como espectador.

## Qué revisar en el teléfono para cerrar la Fase 3

- [ ] Una partida con cada rol: Inocente, Sheriff y Asesino
- [ ] El botón de acción: Atacar y Lanzar red, con su espera
- [ ] Los bots caminan, abren puertas, suben la escalera y no se atoran
- [ ] Ser eliminado y cambiar de jugador en modo espectador
- [ ] Pantalla final, Jugar otra vez y Salir
- [ ] La dificultad: si es muy fácil o muy difícil con cada rol
- [ ] FPS con los 8 personajes durante una partida completa
- [ ] El patio y la exploración de la mansión siguen igual

## Dificultad

Fácil, Normal y Difícil. Empieza en Fácil. En partidas con bots se elige al prepararla; en línea la elige el anfitrión en la sala. Cambia qué tan rápido persigue y ataca el asesino bot, su descanso, los rastros necesarios y el ancho de la red. Los valores están en `RoundConfig.ForLevel`.

## Pociones

Hay 6 frascos repartidos por la mansión; al recogerlos aparece otro en otro lugar a los 20 segundos. Se guarda una y se toma con el botón **Tomar**. Duran 30 segundos: velocidad (naranja), invisible (morado), escudo (azul) y vista (verde). Sirven a todos los roles. Las reglas están en `Core/Potion.cs` y `Round.cs`.

## Elegir personaje

En el menú, **Guardarropa**. En línea también se puede cambiar desde la sala con el botón **Guardarropa**. Hay 8 originales y 4 de la familia (en amarillo), todos gratis, y 6 más en la tienda; se definen en `Resources/Personajes/cazador.json`. Los de la familia se retocan en `Herramientas/Personajes/familia.py`. Los bots usan solo los originales que quedan libres.

## Música

Tres piezas originales: menú, partida y últimos 45 segundos. Se componen y se generan con `python3 Herramientas/Musica/componer.py`, sin grabaciones ni muestras ajenas. En línea solo suena antes y después de la partida, para no estorbar a la voz; con bots queda muy baja. En la sala baja sola cuando alguien habla, y se apaga en el menú con **Música: sí/no**.

## Pasos

En el menú, **Pasos** cambia entre alfombra, madera y sin sonido, con una muestra. Se generan con `python3 Herramientas/Musica/pasos.py`. Suena uno de cada dos pasos y, de los demás, solo la persona más cercana.

## Cómo se juega en línea

1. Todos instalan el mismo APK y eligen **Jugar en familia (en línea)**.
2. Uno toca **Crear sala** y comparte el código de 6 números. Los demás tocan **Entrar con código**.
3. El anfitrión elige la duración y toca **Comenzar**. Los bots completan hasta 8 personajes.
4. Para hablar, mantén presionado **Hablar**. Los eliminados solo se oyen entre ellos.

## Qué revisar para cerrar la Fase 4 (con dos teléfonos o más)

- [ ] Crear sala y entrar con el código, uno con WiFi y otro con datos
- [ ] Verse caminar, abrir puertas y subir la escalera sin brincos
- [ ] Hablar en la sala y en la partida; aceptar el permiso del micrófono
- [ ] Que un eliminado no se oiga con los que siguen en pie
- [ ] Cambiar a modo avión unos segundos y volver: recupera su lugar
- [ ] Terminar la ronda y empezar otra desde la sala
- [ ] FPS durante la partida en línea

Más detalle en `Documentacion/ARQUITECTURA.md`.

## Monedas, tienda y avance

- Las monedas y la experiencia se ganan al **terminar** una partida, con bots o en línea. Salirse antes no da nada.
- Una partida da 20 monedas, más 25 por ganar, 10 por terminar en pie, 3 por rastro y 10 por jugar en línea. Subir de nivel da 50.
- Misiones y logros se pagan solos. Las misiones cambian cada día y son las mismas para toda la familia.
- La tienda vende 6 personajes y 9 accesorios, con precio fijo a la vista. **No hay dinero real, sorteos ni cajas sorpresa, y nada da ventaja en la partida.**
- Los artículos se definen en `Herramientas/Personajes/tienda.py`. Los personajes nuevos van al final de la lista; al agregar, ajustar `ATUENDOS` en `Servidor/src/sala.js`.
- Todo se guarda en el teléfono. Al desinstalar se borra: antes, usa **Perfil y logros > Copiar mi código** y después **Recuperar con código**.
