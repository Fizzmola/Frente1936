# 04 · Inteligencia artificial

**Conclusión:** no cambiar de arquitectura. Faltan cinco comportamientos concretos y No Man's Forest (MIT) tiene las reglas de casi todos.

## Lo que falta

| Hueco | Prueba en nuestro código | Fuente | Tarea |
|---|---|---|---|
| Los sanitarios bot no reaniman | `CanRevive` exige `medic.ControllerId != Soldier.AiController` | `FirstAidSystem.cs` | RX-003 |
| Ver es todo o nada | `Perception.Notices` decide por azar | `VisionRules.cs` | RX-010 |
| Nadie se sorprende ni da la alarma | No hay niveles de alerta en `BotBrain` | `AlertnessSystem.cs` | RX-011 |
| Solo se oyen disparos | Oído a 120 m para disparos | `VisionRules.cs` | RX-012 |
| No se evacúa a los heridos | No hay carga en el núcleo | `CarrySystem.cs` | RX-020 |

## Valores de partida

Son los de No Man's Forest, pensados para otro ritmo de juego. Sirven para empezar a medir, no como valores finales.

- **Primeros auxilios:** paciente a menos de 20 m, sin fuego reciente, sin otro sanitario asignado; en empate, el identificador menor.
- **Percepción:** umbral de 1.000 puntos, hasta 250 por revisión cada 5 tics y pérdida de 50. Postura de pie, agachado y tumbado: 100, 60 y 30 %. Experiencia: 50 % más su valor.
- **Ruido:** 30 m al andar, 15 con sigilo y 60 corriendo.
- **Alerta:** la sospecha dura 30 s; el aviso sale 1 s después y llega a 50 m; la sorpresa cuesta 2 s desde la calma y 1 s desde la sospecha.
- **Contraataque:** tras 10 s de calma, con ventaja de 3 a 2 y 60 s entre intentos.

## Lista de fallos típicos que conviene probar

Sale del documento de diseño del mod de Easy Red 2, que describe defectos de un juego comercial parecido. **No tiene licencia: se usa como lista de comprobación, sin copiar código.**

1. Un soldado dispara y toda su escuadra queda delatada. En Frente debe delatarse solo quien dispara.
2. Visión de 360 grados al entrar en alerta.
3. El bot ve desde los ojos, pero el cañón está detrás del muro.
4. El sanitario se queda a dos metros y medio del caído y no llega.
5. La dispersión de escuadra saca a los soldados de un puente.
6. Defensores mirando a una pared interior en vez de a la ventana.
7. Tumbarse bajo una ventana y no ver nada.
8. Cobertura elegida por el lado expuesto del muro.
9. Un caído se levanta al rendirse su escuadra.

Alguno puede estar ya resuelto en nuestro código. Ninguno se ha probado para este informe: el primer paso es escribir la prueba, y corregir solo si falla.

## Qué no traer

- El conocimiento compartido por bando: rompería la regla de que nadie sabe lo que no ha visto u oído.
- Árboles de comportamiento, GOAP o CrystalAI: otra forma de hacer lo que ya funciona.
- IA con trampas de dificultad. La nuestra se regula con `Skill`.

## Orden

RX-003, luego RX-010, RX-011 y RX-012, y después RX-020 y RX-021. Una regla por tarea y con interruptor, para medir cada efecto contra [AI_BASELINE](../../AI_BASELINE.md).
