# ADR 0002: integración automática en develop

- **Fecha:** 2026-12-16
- **Estado:** aceptada; pedida por el usuario. Pendiente de usar en Windows

## Decisión

| Rama | Quién la avanza | Condición |
|---|---|---|
| `task/...` | Gestor | Cada intento, aunque esté incompleto |
| `develop` | Gestor, sin intervención | Aceptación cumplida y pruebas de todas las tareas anteriores en verde |
| `main` | Usuario, con `INTEGRATE.bat` | Sin revisiones pendientes y todas las pruebas en verde |

Siempre por avance rápido y sin forzar. Las pruebas del propio gestor se omiten en cada integración porque los agentes no pueden modificarlo; `SETUP.bat` las ejecuta.

## Cuándo se necesita al usuario

- **Decisión importante (`humano`):** elegir motor, cambiar alcance, gastar, instalar. Solo se detienen las tareas que dependen de ella.
- **Vistazo posterior (`revision`):** algo que hay que mirar o jugar. El desarrollo sigue; se exige antes de pasar a `main`.

## Consecuencias

- El código verificado que espera una decisión ya está en `develop`.
- Una tarea bloqueada no contamina a las demás. Al retomarla se le incorpora `develop`; si hay conflicto, el gestor se detiene sin perder nada.
- Dos tareas bloqueadas en la misma ejecución la detienen: suele indicar un problema común.
- La protección de `main` la aplica el gestor, no GitHub. Alguien con acceso podría subir directamente.
