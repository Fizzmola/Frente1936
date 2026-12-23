# 20 · Plan de implementación

Propuesta. **Nada empieza hasta que lo apruebes.** Cada tarea es una rama propia; el detalle está en [21](21_TAREAS_CLAUDE_CODEX.md).

## P0 · Asegurar la base

| Tarea | Qué | Impacto | Tamaño | Depende de | Dónde |
|---|---|---|---|---|---|
| RX-001 | Ver la candidata en Unity y fijar la base | Muy alto | Media | - | pc |
| RX-002 | Medir la deformación de mallas en la gráfica | Alto, por confirmar | Pequeña | RX-001 | pc |
| RX-003 | Sanitarios de la IA que reaniman | Alto | Pequeña | RX-001 | cualquiera |
| RX-004 | Portátil capaz de ejecutar las pruebas | Medio | Pequeña | - | portátil |

## P1 · Mejorar la batalla

| Tarea | Qué | Impacto | Tamaño | Depende de | Dónde |
|---|---|---|---|---|---|
| RX-010 | Detección acumulada | Alto | Media | RX-001 | cualquiera |
| RX-011 | Calma, sospecha, alarma y aviso a voces | Alto | Media | RX-010 | cualquiera |
| RX-012 | Oír pasos, carreras y motores | Alto | Pequeña | RX-010 | cualquiera |
| RX-013 | Desglosar el coste de un soldado | Alto | Pequeña | RX-002 | pc |
| RX-014 | Soldados lejanos con animación horneada | Muy alto | Grande | RX-013 | pc |
| RX-015 | Comprobar que el sonido repetido ha desaparecido | Alto | Pequeña | RX-001 | pc |
| RX-016 | Pasos grabados por superficie | Medio | Pequeña | RX-015 | pc |
| RX-017 | Asomarse y contener la respiración | Medio | Media | RX-001 | cualquiera |
| RX-018 | Comparar Mono con IL2CPP | Alto, por confirmar | Pequeña | RX-002 | pc |

## P2 · Calidad y contenido

| Tarea | Qué | Impacto | Tamaño | Depende de | Dónde |
|---|---|---|---|---|---|
| RX-020 | Arrastrar a un herido | Medio | Media | RX-003 | cualquiera |
| RX-021 | Contraataque y peinado | Medio | Media | RX-011 | cualquiera |
| RX-022 | Invariantes de las armas | Medio | Pequeña | - | cualquiera |
| RX-023 | Hojas de contacto y auditor ampliado | Alto | Media | - | cualquiera |
| RX-024 | Casas aragonesas por ficha de datos | Alto | Grande | RX-023 | cualquiera |
| RX-025 | Desgaste de fachadas y tejas | Medio | Media | RX-001 | pc |
| RX-026 | Vegetación española | Medio | Media | RX-014 | pc |
| RX-027 | Mejorar el camión actual | Medio | Media | RX-001 | pc |
| RX-028 | Prueba de iluminación en espacio lineal | Alto, por confirmar | Media | RX-001 | pc |

## P3 · Decisiones técnicas

| Tarea | Qué | Impacto | Tamaño | Depende de | Dónde |
|---|---|---|---|---|---|
| RX-030 | Rejilla para percepción y vecinos | Bajo hoy: 200 cuestan 0,18 ms | Media | RX-010 | cualquiera |
| RX-031 | Trozos al romper muros | Medio | Media | RX-001 | pc |
| RX-032 | Decidir si se pasa a URP | Medio | Grande | RX-014, RX-028 | pc |
| RX-033 | Encontrar el primer tic que diverge | Medio | Pequeña | - | cualquiera |
| RX-034 | Zanjas localizadas | Medio | Media | RX-001 | cualquiera |

## P4 · Multijugador

| Tarea | Qué | Impacto | Tamaño | Depende de | Dónde |
|---|---|---|---|---|---|
| RX-040 | Dos procesos en el mismo PC | Bajo hoy | Grande | RX-033 | cualquiera |
| RX-041 | LAN y cooperativo contra bots | Bajo hoy | Grande | RX-040 | cualquiera |

## Orden recomendado

```text
RX-001 ver la candidata y fijar la base
  ├─ RX-002 deformación en la gráfica ─ RX-018 IL2CPP
  │     └─ RX-013 desglose ─ RX-014 animación horneada ─ RX-026 vegetación
  ├─ RX-003 sanitarios bot ─ RX-020 arrastre
  ├─ RX-010 detección ─ RX-011 alerta ─ RX-021 contraataque
  │          └─ RX-012 pasos
  └─ RX-015 sonido repetido ─ RX-016 pasos grabados
```

RX-022, RX-023 y RX-033 no dependen de nada y pueden hacerse en cualquier momento, también con Codex.

## Tamaños

| Tamaño | Cambio esperado | Texto que genera el agente |
|---|---|---|
| Pequeña | Hasta unas 200 líneas | 5.000 a 15.000 tokens |
| Media | 200 a 700 líneas | 15.000 a 50.000 tokens |
| Grande | Más de 700 líneas o varias partes; se divide antes de empezar | Más de 50.000 tokens |

Son órdenes de magnitud razonados, no medidas. En reloj, escribir es lo de menos: mandan las pruebas, las compilaciones de Unity y tu revisión.

## Cómo se ha estimado el ahorro

El ahorro es la parte de la tarea que ya viene resuelta: reglas, valores de partida, algoritmo o recurso. Excluye pruebas, integración y revisión, que no se ahorran. Por eso casi ningún rango pasa del 50 %, salvo en recursos ya hechos y en el transporte de red.

## Reglas de aceptación

1. Una mejora por rama, con interruptor cuando cambie el equilibrio.
2. Medir antes y después con la misma semilla y equipo.
3. Lo que no se ha visto en Unity se etiqueta como candidata.
4. Si no mejora, se descarta y se anota.
5. Todo recurso externo entra con su ficha en `ASSET_LICENSES.md` en el mismo commit.
