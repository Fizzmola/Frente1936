# ADR 0005: Unity no se compila en GitHub Actions

- **Fecha:** 2026-12-16
- **Estado:** vigente. Revisar si cambian las condiciones o la licencia

## Motivo

Técnicamente es posible: GameCI documenta cómo activar una licencia Personal con secretos del repositorio. Pero las condiciones actuales de Unity (30 de junio de 2026, secciones 2.4 y 2.5) reservan los procesos automáticos sin interfaz, incluidas compilaciones, pruebas y tareas hechas por agentes de IA, a la suscripción de pago Unity Build Server, y la excluyen con Unity Personal. La sección 2.8 limita además el uso del editor en servidores de terceros.

No somos abogados y las condiciones no aclaran todos los casos. Ante la duda se toma la lectura prudente.

## Qué se hace

- El editor lo abre y lo usa el usuario, con su interfaz, en su PC. La build se hace desde el menú **Frente 1936 → Compilar para Windows**.
- El gestor y los agentes corrigen código, pero **no ejecutan Unity** por su cuenta.
- GitHub sigue validando el núcleo y que `game/` compila contra firmas mínimas. **Eso no es una validación en Unity** y no se presenta como tal.
- El juego se mantiene en Unity. Si la automatización llegara a ser imprescindible, las opciones son Unity Pro con Build Server, de pago, o volver a comparar motores.

Fuentes: <https://unity.com/legal/editor-terms-of-service/software>, <https://game.ci/docs/github/activation>.
