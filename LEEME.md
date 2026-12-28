# Mystery Hunt

Juego 3D de misterio para Android. Unity 6.3 LTS (6000.3.30f1), C#, URP.

**Estado: Fases 1 y 2 en un APK de prueba, generado el 28 de diciembre de 2026. Falta probarlo en un teléfono.**

- Fase 1: personaje, cámara en tercera persona, controles táctiles y patio de entrenamiento.
- Fase 2: mansión abandonada de dos pisos, con 12 habitaciones y dos pasillos, jardín, 14 escondites y 11 rastros en 7 zonas de investigación.

Al abrir el juego se elige el mapa. El botón **Mapas** regresa a esa pantalla.

## Qué está probado y qué no

| Parte | Estado |
|---|---|
| Reglas de movimiento, salto, resistencia, animación, mallas 3D, órbita de cámara y metas (`Scripts/Core`) | Ejecutadas y probadas fuera de Unity, traduciendo el mismo código C# a TypeScript |
| Mapa: aparición, puerta, escalera, cajas, pasillo y las 4 pistas alcanzables | Recorrido completo simulado |
| Reglas de escondites, zonas, investigación y metas | Pruebas automáticas ejecutadas en C# |
| Mansión: todas las zonas, puertas, escondites, interruptores y rastros se alcanzan | Recorrido simulado con el tamaño real del personaje (`Herramientas/Mapas/recorrer.py`) |
| Capa de Unity (`Gameplay`, `UI`, `App`, `Editor`) | Compila contra las librerías de Unity 6000.3.30f1 (**Actions > Revisar código**). Compilada completa por Unity y empaquetada en el APK. **Sin ejecutar todavía en un teléfono** |
| APK en un teléfono real | **Sin probar todavía** |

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

Más detalle en `Documentacion/ARQUITECTURA.md`.
