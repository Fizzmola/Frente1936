# Informe de la sesión · 18–20 de diciembre de 2026

Desarrollador: Claude Code (Opus 5.5), con Codex en una revisión de solo lectura. Trabajo hecho en el worktree `C:\Users\<usuario>\Documents\Frente1936-vega`, sin tocar la copia principal `Frente1936` (sigue en `fix/revision-jugable-pueblo` con sus cambios locales sin guardar). Coste añadido: **0 €**.

> **Resumen en una línea.** La Vega pasa a tener una **Ofensiva completa** (Era → Plaza → Huerta). Todas las armas **suenan con grabaciones CC0** y tienen retroceso, recarga y cerrojo propios. Hay **dos armas nuevas elegibles** y una orden de escuadra nueva, y el **atasco de la IA baja del 13 % al 4–5 %**. Todo está integrado en `develop`. **Nada se ha visto aún en Unity:** esa prueba es tuya.

## 1. Dónde está y cómo jugarlo

| | |
|---|---|
| Rama de integración | `develop` = commit del cierre de este informe (ver `git log`) |
| `main` | **Sin tocar** (`ce2a1d0`). Solo avanza con `INTEGRATE.bat`, tras tu revisión |
| Carpeta para abrir en Unity 6000.3.23f1 | `C:\Users\<usuario>\Documents\Frente1936-vega\game` |
| Etiqueta en el menú | **Alfa 0.5.0 · CANDIDATA F03-040 · Vega en Ofensiva · carabina de palanca y escopeta · escuadras: conmigo y cubríos** |
| Si ves «Alfa 0.3.0 · revisión 8» | Has abierto la carpeta antigua (`Frente1936`) |

Rutas de prueba en Unity, de la más completa a la más concreta:

1. [Candidata F03-040](evidence/f03-040-candidata.md): mapa, combate, armas nuevas, audio y escuadra.
2. [Recargas F03-039](evidence/f03-039-recarga-cerrojo.md) y [sonido F03-037](evidence/f03-037-sonido-armas.md) / [F03-038](evidence/f03-038-sonido-resto-armas.md).
3. [Plaza y bajada a la Huerta](VEGA_RECORRIDO.md).

## 2. Bloques, en orden

| Bloque | Rama · commit | Qué cambia para el jugador |
|---|---|---|
| Vega: Plaza y bajada | `task/vega-recorrido-enlisted` · `ed3dc51` | La iglesia es de piedra, con nave alta y campanario macizo; antes el campanario era solo imagen y estaba dentro de la nave. El ayuntamiento tiene dos plantas y su letrero, balcón y reloj miran a la Plaza; antes el letrero no aparecía. Los interiores tienen recorridos y coberturas reales. La Ronda lleva rodadas y el atajo, una escalera con portillo. |
| F03-036 Sensación de armas | `…sensacion-de-armas` · `a01235e` | Cada arma tiene su retroceso y su vuelta automática. Las ráfagas abren la dispersión y el subfusil, la pistola y el fusil ametrallador pierden daño con la distancia. |
| F03-037 Sonido de fusil y subfusil | `…sonido-fusil-subfusil` · `9507b61` | Mosin Nagant y Carl Gustav M45 grabados, con toma cercana y lejana, también para los bots. |
| F03-038 Sonido del resto | `…sonido-resto-armas` · `5651d56` | Mosquetón (Springfield 1917), fusiles ametralladores (AK-47 tiro a tiro) y pistola (Colt 1911). |
| F03-039 Cerrojo y recarga | `…recarga-cerrojo` · `286da36` | Cerrojo entre disparos y recargas con cada golpe sincronizado con la animación. Se cancelan si se corta la recarga. Codex revisó los tiempos. |
| F03-040 **Candidata** | `…candidata-enlisted` · `a450d12` | Ofensiva de la Vega en el botón JUGAR, mira libre de manos, encarar según el arma, hitmarker solo con daño confirmado, orden «Cubríos aquí» (U), carabina de palanca y escopeta, y mezcla de audio en tres planos. |
| F03-041 Atascos | `…atascos-vega` · `3baa368` | Las puertas existen para la IA, las fachadas cerradas son macizas y los bots no se amontonan en la misma cobertura. |
| F03-042 Esquinas | `…roces-esquinas` · `d5dde5c` | Los bots ya no cortan esquinas ni van y vienen junto a las paredes. |
| F03-043 Diagnóstico | `…indecision-ia` · `59918e1` | Solo una métrica nueva: la indecisión de la IA, medida por pareja de acciones. Sin cambios de juego. |

## 3. Resultados medidos (no en Unity)

**IA (Vega, `Frente.Headless`).** El atasco es el porcentaje de decisiones de viaje sin avance.

| | Al empezar | F03-041 | F03-042 |
|---|---|---|---|
| Conquista | 13,4 % | 6,3 % | **4,2 %** |
| Ofensiva | 13,3 % (con el primer reparto de bases) | 9,1 % | **4,8 %** |

- **Victorias en 6 partidas tras F03-042:** Conquista 2–4 y Ofensiva 4–2, todas terminadas con motivo. El Asalto 10 contra 10 queda en 10/30 victorias del ataque, dentro del rango 5–25 de su prueba.
- **Pruebas:** el núcleo pasa **172/172**, con pruebas nuevas de manejo de armas, rutas de la Vega, recorridos y daño de la candidata, y puertas en la rejilla. `Unity.CompileCheck` da **0 errores y 0 avisos** en cada bloque.
- **Unity real:** al abrir el proyecto, el registro del editor (`Editor.log`) mostró la importación **sin errores de compilación** (comprobado el 19-12). Es la única señal directa del editor de toda la sesión.

## 4. Decisiones que conviene conocer

- **No se copiaron recursos de otros juegos**, aunque se pidió «copiar al máximo». CLAUDE.md lo prohíbe, el repositorio es público y sería una infracción. Enlisted se usó como modelo de diseño.
- **Todo el audio es CC0:** The Free Firearm Sound Library, SpringySpringo y BMacZero, registrados en `ASSET_LICENSES.md` con hashes y regenerables con `tools/importar_disparos.py` y `tools/importar_recargas.py`. Son **aproximaciones**: ninguna grabación es del arma exacta de 1936. Se descartó un paquete CC BY-SA por no ser CC0 ni CC BY.
- **Escopeta solo del jugador.** En manos de bots cruzaban calles al descubierto, y el Pueblo de pruebas superaba su límite de exposición (83,7 por mil frente a 80).
- **Casas cerradas.** En la Vega solo se entra en los edificios con función; 10 casas son fachadas. Al hacerlo apareció un fallo del núcleo (soldados que reaparecían dentro de casas) y se corrigió para todos los mapas.
- **Equilibrio:** se reajustaron las bases de la Ofensiva y los refuerzos del Asalto 10 contra 10. Las pruebas no se rebajaron.
- **Intento retirado:** una permanencia mínima de 1,5 s por acción bajaba la indecisión del 26 % al 20 %, pero rompía el transporte, las obras y la exposición en calle. No se integró. Queda propuesta **F03-044** con un enfoque por causa.
- **No se usó `gestor.py cerrar`:** habría subido en bloque los materiales generados por Unity y cambiado la carpeta a `develop` con el editor abierto. El cierre se hizo a mano con el mismo resultado (cola, estado, pruebas y avance rápido de `develop`).

## 5. Pendiente

1. **Tu prueba en Unity**, con las rutas de la sección 1. Es lo único que valida aspecto, sensación, mezcla de audio y comportamiento visible.
2. Si la apruebas: **`INTEGRATE.bat`** para pasar `develop` a `main`.
3. **F03-044:** indecisión de la IA por causa (cola, `docs/BACKLOG.json`).
4. Sin tocar en esta sesión: F01-001 (benchmark en Unity, bloqueado), build de Windows y modelos DP/Mosin de TastyTony y Pichuliru (CC BY 4.0, evaluados pero no integrados).
5. Las carpetas `game/Assets/Resources/**/Materials*` que generó Unity siguen **sin subir**: el juego asigna sus materiales por código y no las necesita.

## 6. Limitaciones honestas

- Las reglas del repositorio (ADR 0005) impiden que un agente ejecute Unity. Todo lo visual y sonoro está **sin ver ni oír**.
- Las cifras de IA salen de muestras de 3 a 6 batallas por modo, con mucha variación entre semillas, y no prueban un equilibrio fino.
- Las rutas de recursos, los hashes y los resultados son reales y reproducibles con los comandos citados en cada evidencia.
