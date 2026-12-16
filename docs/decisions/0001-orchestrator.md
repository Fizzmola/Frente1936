# ADR 0001: gestor local en Python

- **Fecha:** 2026-12-16
- **Estado:** aceptada; pendiente de validar en Windows (F00-A05)

## Decisión

Python 3.9+ solo con biblioteca estándar. No se sabía qué había instalado en el PC. PowerShell viene con Windows, pero no se podía probar en la sesión de arranque; Python sí, y su instalación es gratuita y no exige administrador.

## Consecuencias

- **Ramas.** Sustituido por [ADR 0002](0002-develop-integration.md).
- **El gestor hace los commits y las pruebas.** El agente no puede declarar por sí solo una tarea como hecha.
- **Bloqueo del sistema operativo.** Se libera al morir el proceso, sin PID obsoletos.
- **Trabajo interrumpido.** Se guarda como WIP en su rama; nunca se descarta.
- **Rutas protegidas.** Los cambios de un agente en la guía, la cola o el gestor se apartan y la tarea se bloquea.
- **Subida.** Solo si GitHub CLI confirma el destino exacto y una visibilidad autorizada. Desde el 2026-12-16 se admite público, por decisión del usuario. Nunca se fuerza.

## Límites conocidos

- Las pruebas ejecutan código escrito por los agentes con los permisos del usuario. No hay aislamiento adicional.
- Un intento en curso puede rebasar los 90 minutos hasta su propio máximo de 45: no se corta una escritura por el límite global.
- Los créditos adicionales solo se detectan si la CLI los comunica, y al terminar el intento.
- Si Windows mata solo el proceso Python, un agente podría quedar vivo. Comprueba el Administrador de tareas antes de reanudar en ese caso.
