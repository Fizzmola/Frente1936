# Primera prueba en Unity · rama `task/galeria-jugable`

Proyecto: `C:\Users\<usuario>\Documents\Frente1936-candidata-2\game` (Unity 6000.3.23f1).
Nadie ha pulsado Play en esta rama todavía (ADR 0005). Esta hoja ordena qué mirar primero y cómo salir de cada fallo.

## Qué reúne la rama

| Línea | Ramas | Estado |
|---|---|---|
| P1 | `task/P1-arreglos-partida`, P1-04 (mira con altura) | incluida |
| P2 | fusil, movimiento, soldados, puntería (`task/P2-candidata`) | incluida |
| P3–P6 | casas, utilería, plano de La Vega, bots, guardado, L0 (`task/P3-P6-candidata`) | incluida |
| Galería | soldados, clips, armas y edificios de Blender | incluida |
| Interfaz | menú, despliegue y HUD nuevos | incluida |
| Batalla | soldados animados (`FiguraAnimada`) | incluida |
| Fuera | P0-03, P0-07, P0-08/10 (herramientas, documentación y puerta de prueba) | sin reunir a propósito |

## Orden de la prueba (unos 10 minutos)

1. **Abrir el proyecto.** La primera importación de `Resources/Galeria` tarda. Si la consola avisa de que los clips no son Legacy, `GaleriaImportador` los reimporta solo.
2. **Menú.** Soldado grande a la derecha, letra Bahnschrift y esquinas redondeadas.
3. **Entrenamiento › Galería de modelos.**
   - Si el soldado camina de espaldas, pulsa **F9**. El giro se guarda y la batalla lo usa también.
   - Prueba a andar, correr, saltar, agacharte, asomarte con Q/E, recargar, disparar y cambiar de arma.
4. **Entrenamiento › Campo de pruebas plano (L0).** Tus compañeros de escuadra deben verse con los modelos nuevos: andan, se agachan, disparan y recargan.
5. **Partida rápida.**
   - Despliegue: fichas de clase, armas y botón Desplegar.
   - HUD: minimapa, munición y escuadra.
   - Mira de lejos a otros soldados: el arma que llevan debe ser la suya (Mosin o Mauser, Degtyarev con plato, subfusil). Al disparar, el fogonazo sale de su cañón.
6. **Bajas.** Los caídos deben quedar tendidos con una de tres muertes.

## Si algo sale mal

| Síntoma | Salida rápida |
|---|---|
| Soldados de espaldas | F9 en la galería |
| Soldados enormes, diminutos o retorcidos | Ajustes › Gráficos › «Soldados animados» desactivado (vuelven los cubos) y avisar |
| Soldados en pose T sin moverse | los clips no se importaron como Legacy: reimportar `Assets/Resources/Galeria` |
| Fogonazo lejos del arma | avisar: la boca se calcula con la malla del arma (`FiguraAnimada.Boca`) |
| Partida lenta con muchos soldados | desactivar «Soldados animados» y avisar con los FPS |

## Pendiente conocido

- En primera persona el arma propia sigue siendo la de `Gunsmith`, no la malla de Blender. Los demás soldados sí llevan la malla nueva.
- Montado en camión, el soldado va agachado: no hay clip de ir sentado.
- Los cuerpos caídos ya no sueltan el arma al lado.
