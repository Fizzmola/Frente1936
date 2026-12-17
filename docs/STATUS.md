# Estado

<!-- AUTO -->
- Actualizado: 2026-12-17T13:49:08+00:00
- Rama de trabajo: `task/F03-023-camion-en-unity-subir-conducir-y-bajar`
- Tarea: F03-023 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A05, F00-A06, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-010, F02-011, F00-A10, F03-005, F03-006, F03-007, F02-012, F02-013, F03-008, F03-009, F03-010, F00-A11, F00-A12, F03-011, F03-012, F03-013, F03-014, F03-015, F03-016, F03-017, F03-018, F03-019, F03-020, F03-021, F03-022, F03-023, F03-024, F03-025, F03-027
- Bloqueadas: F01-001
- Última sincronización conocida: pendiente (no comprobado)
<!-- /AUTO -->

## Alfa 0.3.0

- **Jugabilidad y presentación.** Entrenamiento con dianas 3D, instructor y vendaje. El despliegue y la reaparición usan las preferencias de función, escuadra y clase. En batalla hay armas con manos y animaciones, soldados articulados, trincheras visuales y adoquines. El perfil recoge medallas y estadísticas por clase.
- **IA.** Conquista, Ofensiva y Asalto se ejecutan sin gráficos. F02-010 reduce las dudas, F02-012 coordina los avances y F02-013 reduce la exposición en las calles de Pueblo. Las variantes, los resultados y el efecto del vendaje sobre el equilibrio están en [AI_BASELINE.md](AI_BASELINE.md).
- **Belchite.** El catálogo histórico y el contraste de fuentes están preparados. El recorte y la fecha jugable siguen por decidir. [Preparación de Belchite](BELCHITE.md) · [Catálogo histórico](HISTORICAL_RESEARCH.md)

## Validación de la candidata

| Comprobación | Estado |
|---|---|
| Pruebas automáticas y compilación contra las firmas de Unity | Pasadas. Ver [VALIDATION.md](VALIDATION.md) |
| Play en Unity 6000.3.23f1 | El registro acredita un arranque en `b3c2325`. El recorrido completo sobre el `develop` actual queda pendiente |
| Ejecutable de Windows | Pendiente. Es el requisito abierto de F01-001 |
| Rendimiento del juego en el PC | Pendiente. El benchmark de simulación se recoge aparte en [PERFORMANCE.md](PERFORMANCE.md) |
| Miras FPS del PR #2 | Pendientes de capturas comparadas en Unity. El parche sigue en borrador |

## Recorrido de prueba en Unity: bloques 1 y 2 (17-12-2026)

**Commit que hay que probar: `6238710`** (`develop`, F03-021 integrada). Contiene el bloque 1 (F03-011 a F03-016) y el bloque 2 (F03-017 a F03-021). Todo se comprobó en la nube con pruebas, compilación contra las firmas de Unity y partidas autónomas. Ningún efecto visual ni sonoro se ha visto ni oído todavía. Hay que recorrerlo una sola vez, en orden, desde Conquista 32 contra 32.

1. **Arranque.** Abrir `game/` en `6238710` o un commit posterior de `develop` con Unity 6000.3.23f1 → Play → **Pueblo de pruebas** (Conquista 32 contra 32) → bando Republicanos.
2. **Fotos.** Con la cámara libre o en espectador, pulsar **F6** «Calle» y **F7** «Plaza» y hacer una captura en cada una. *Verificar:* camino de tierra, cal con zócalo, disco de captura, luz, la casa hueca y la barricada naranja en el minimapa.
3. **Controles.** Desplegar como Fusilero.
   - Correr por la calle principal, agacharse, tumbarse y apuntar.
   - *Verificar:* la ayuda inferior muestra las teclas reales, y F2 la reduce u oculta.
4. **Sanitario.** Cambiar a Sanitario en el despliegue y buscar a un compañero herido (cruz roja).
   - Mantener la tecla de vendar 3 s.
   - *Verificar:* el aviso, la barra, el sonido, el brazalete y el mosquetón.
5. **Granada.** Desplegar como Asalto y pulsar **G** mirando hacia la Plaza a dos distancias.
   - *Verificar:* el arco, el reposo con humo, la explosión, el polvo, la sacudida y el contador. La tercera granada no sale.
6. **Casa con dos accesos.** Desde la calle lateral oeste, entre Norte y Plaza, entrar por la **puerta oeste** (x 97, y 49). Recorrer el interior en primera y en tercera persona y salir por la **puerta este** a la calle principal.
   - *Verificar:*
     - El tejado se oculta dentro.
     - Los dinteles y las jambas se ven.
     - No se atraviesan muros visibles ni hay muros invisibles.
     - La cámara no sube por encima de 2,6 m dentro.
7. **Barricada.** Ir con el Asalto al **callejón oeste de la Plaza**, entre las dos manzanas al oeste de ella (x 80, y 62–70). Lanzar una granada a unos 10 m.
   - *Verificar:*
     - El impacto y la rotura, con polvo grande, astillas, escombros planos y el sonido de madera.
     - El modelo cabe en su caja.
     - Se cruza el hueco sin tropezar con nada invisible.
     - **F5/F9** guardar y cargar con la barricada rota.
8. **Rehacerla.** Desplegar como **Apoyo**, ir junto a la barricada rota y mantener la tecla de vendar 5 s, quieto.
   - *Verificar:*
     - La barra, los golpes de martillo y el polvo; el modelo vuelve y el paso se cierra.
     - El aviso «Tu bando ya rehízo esta barricada» al intentarlo otra vez.
     - Con alguien en el hueco no deja.
9. **Bots.** En espectador, seguir con **Tab** a un Sanitario, a un Asalto y a un Apoyo.
   - *Verificar* los motivos «atiende a un herido», «lanza una granada», «rompe una barricada», «espera a que estalle la granada», «se aparta de una granada de los suyos» y, más raro (≈0,1 por partida), «rehace la barricada».

Resultados esperados y límites de cada punto: [VALIDATION.md](VALIDATION.md), secciones F03-011 a F03-021. Las medidas de la IA están en [AI_BASELINE.md](AI_BASELINE.md).

**Pendiente de verificar en el editor:** todo lo marcado como *Verificar* arriba. Nada visual ni sonoro está probado. Otros puntos dudosos:

- Que el tejado de la casa no se estire.
- Que la rueda y la puerta de la barricada estén bien orientadas.
- Que el polvo de la rotura no se recorte en combates muy cargados (tope de efectos).
- Que el mobiliario de la casa no se solape con los soldados.

## Bloques siguientes

- **Bloque 2, interiores y destrucción:** hecho en la nube (F03-017 a F03-021). Falta la revisión visual del recorrido anterior.
- **Bloque 3, Belchite y primer vehículo:** el sector provisional de Belchite ya tiene campanario, ruinas y cajas comunitarias CC0. En Partida personalizada usa **F6** (Plaza), **F7** (Patio) y **F8** (Ruinas) en cámara libre. Pendiente de ver en Unity. El camión continúa en su [checkpoint `4d5890f`](https://github.com/Fizzmola/Frente1936/commit/4d5890f), con los pendientes en el [relevo del camión](https://github.com/Fizzmola/Frente1936/blob/ef27b92/docs/HANDOFF.md).
- **Reaparición por sectores:** sigue como propuesta, aplazada a petición del usuario.

## Siguiente prueba

En Unity 6000.3.23f1, completar el recorrido de los bloques 1 y 2 de arriba (commit `6238710`) y [el recorrido general](VALIDATION.md#recorrido-de-prueba-en-unity). Si funciona, generar el ejecutable desde **Frente 1936 → Compilar para Windows** y ejecutar `BENCHMARK.bat --caso batalla_64_player`. Registrar el commit, la build y el resultado para cerrar F01-001 y retomar F03-001. **F01-001 sigue abierta hasta que se registren el resultado de la prueba, la build y el benchmark.**
