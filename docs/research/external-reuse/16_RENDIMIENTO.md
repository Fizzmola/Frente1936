# 16 · Rendimiento

**Conclusión:** la simulación no es el problema hasta 200 combatientes. Lo es dibujar y animar soldados.

## Lo medido (en documentos anteriores)

| Medida | Resultado | Equipo |
|---|---|---|
| Solo simulación, 64 | 0,05 ms de media | Linux compartido, .NET 10 |
| Solo simulación, 200 | 0,18 ms | Igual |
| Solo simulación, 1.000 | 4,11 ms | Igual |
| Arén, 64, 1440p, antes de optimizar | 120 FPS; 1 % peor, 52 | RTX 4080 SUPER |
| Arén, 64, 1440p, soldados optimizados | 160 FPS; 1 % peor, 51 | Igual, una sola medida |
| Arén sin soldados, antes de optimizar | 263 FPS; 1 % peor, 94 | Igual |

Después se añadieron más detalle, sombras y luz. **No hay medida del estado actual en el equipo de referencia**, así que no se puede afirmar que mantenga 60 FPS estables.

## Orden de trabajo

| Paso | Qué | Tarea |
|---|---|---|
| 1 | Medir la candidata actual | RX-001 |
| 2 | Deformación de mallas en la gráfica | RX-002 |
| 3 | IL2CPP frente a Mono | RX-018 |
| 4 | Desglose por soldado | RX-013 |
| 5 | Animación horneada de lejos | RX-014 |
| 6 | Memoria: unos 890 MB de C# sin causa conocida | Con el perfilador de memoria, dentro de RX-013 |
| 7 | Rejilla de percepción, solo por encima de 200 | RX-030 |

## El 1 % peor

Es lo que se nota como tirón y no ha mejorado. Sospechosos anotados: búsquedas de ruta (ya reducidas), carga de recursos en mitad de la batalla y recolección de memoria. La media de FPS no basta para dar nada por bueno.

## Escalas

| Escala | Estado razonable |
|---|---|
| 32 contra 32 | Objetivo actual. Falta medirlo tras los últimos cambios |
| 50 contra 50 | Plausible tras los pasos 2 a 4. Sin prueba |
| 100 contra 100 | Necesita animación horneada y menos mallas por soldado |
| 250 o más | Exploratorio |

## Cifras ajenas

- Project Frontline publica 2.592 FPS con 128 NPC, pero a 480 × 270 y con su propio render. No son comparables.
- El récord de «10.000 personajes con 20 llamadas» de chenjd usa el mismo clip acompasado en todos.
