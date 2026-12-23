# Investigación

[2026-12-16-codex](2026-12-16-codex/ANALISIS_FRENTE1936.md): informe de OpenAI Codex sobre 25 juegos, en 11 documentos, conservado sin cambios. Algunas afirmaciones sobre el estado del proyecto son anteriores a la simulación actual.

## Cruce con el plan

| Tarea de Codex | Situación | Dónde |
|---|---|---|
| RGD-01 Motor y benchmark | En cola | F00-002, F00-004 (hecha), F01-002 |
| RGD-02 Preset con validación | En cola; criterios de Codex incorporados | F02-002 |
| RGD-03 Estado, reloj y semilla | Hecho, salvo la instantánea | F02-001 |
| RGD-04 Conquista y tickets | Hecho; faltaba el desempate explícito | F02-006 |
| RGD-05 Navegación y atascos | Hecho; faltan casos límite | F02-006 |
| RGD-06 Reparto de objetivos | Hecho | F02-004, F02-005 |
| RGD-07 Percepción y memoria | Hecho, con auditoría | F02-003 |
| RGD-08 Cámaras FPS/TPS y espectador | Escrito; falta abrirlo en Unity | F01-001, F03-001 |
| RGD-09 Transferencia de control | Núcleo hecho y probado | F03-002 |
| RGD-10 Ofensiva y Asalto | **Nueva** | F04-001 |
| RGD-11 Informe pospartida | Métricas hechas; falta el informe | Fase F04, se creará la tarea al llegar |
| RGD-12 Fuentes de Belchite | **Nueva**; no depende del código | Fase F05, se creará la tarea al llegar |
| RGD-13 Geometría de Belchite | **Nueva** | Fase F05, se creará la tarea al llegar |
| RGD-14 Menú de presets | Menú básico escrito | F02-002, F03-003 |
| RGD-15 Perfil e historial | **Nueva** | Fase F04, se creará la tarea al llegar |
| RGD-16 Comparación 20/64/100 | En cola | F01-002 |
| RGD-17 Build sin red | En cola | F01-001, F03-003 |
| RGD-18 Órdenes con acuse | **Nueva** | Fase F04, se creará la tarea al llegar |
| RGD-19 a RGD-23 | Fases F07, F08, F10 y F12; se detallarán al llegar | Hoja de ruta |
| RGD-24 200, 500 y 1.000 | Experimental, F13 | Hoja de ruta |

## Adoptado

- 30 partidas sin jugador por modo como mínimo, con invariantes. Ya es una prueba automática.
- Asalto como Ofensiva de una sola fase, con el mismo código.
- Orden fijo dentro del paso: primero capturas y refuerzos, después el final.
- Órdenes con acuse, caducidad y motivo si no se pueden cumplir.
- Evidencia histórica A/B/C por elemento.
- El perfil aplica cada resultado una sola vez, con identificador de partida.

## Diferencias que se mantienen

- **Perfil:** Codex propone SQLite. Se mantiene JSON con informes inmutables mientras sea local y de un jugador; SQLite se valorará con el servidor.
- **Decisiones lejanas a menor frecuencia:** no hace falta a 64 combatientes, y podría alterar resultados. Se medirá antes.

## Reutilización externa (2026-12-23)

Repositorios, recursos libres, licencias y 29 tareas propuestas: [resumen ejecutivo](external-reuse/00_RESUMEN_EJECUTIVO.md) e [índice](external-reuse/README.md). Estado: **PROPUESTA**, sin aprobar.
