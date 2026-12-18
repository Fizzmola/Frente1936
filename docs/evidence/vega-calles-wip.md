# WIP — Calles y huellas de Pueblo de la Vega

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`.

## Estado recuperable, no aceptación

Bloque en curso sobre `3068c09`. Corrige la inversión Y de `Shapes.Ribbon`, sustituye las dos fuentes de calles por la orden `street ax ay bx by ancho road|path|plaza [threshold|interior]` y comparte los datos con Unity. Las uniones entre tramos se recortan para no duplicar pavimento.

Se han reordenado huellas y obstáculos para eliminar las superposiciones encontradas en la auditoría. El plano editorial anterior aún debe regenerarse desde los mismos datos; no se presenta como actualizado ni como captura de Unity.

## Comprobaciones pendientes al crear este WIP

- Carga completa del escenario y geometría de calles: aún aparece una superposición entre caminos secundarios de desembarco.
- Prueba dirigida del Callejón y del atajo de labor.
- Giro real del camión por la Ronda y comparación de atascos semillas 57–62.
- Serialización de la nueva orden y conservación de Arén.
- Revisión visual en Unity, escala a pie de calle, mobiliario, puertas, escaleras, techos y cimientos.

Este commit conserva trabajo recuperable. No cierra la revisión ni declara el trazado aprobado.
