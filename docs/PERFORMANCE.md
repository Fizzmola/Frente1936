# Rendimiento

**No hay mediciones.** Ninguna cifra de este documento es un resultado.

Objetivo aspiracional: 60 FPS (16,67 ms) a 1440p con 1.000 participantes en una batalla representativa del PC del usuario.

Requisitos que debe cubrir el protocolo (F00-002):

- Casos separados: renderizado, estado y navegación, IA de juego, y partida representativa. El primero no valida una batalla.
- Entidades totales: 100, 250, 500 y 1.000; después 2.000 y, si tiene sentido, 5.000.
- Punto de partida: 15 s de calentamiento, 60 s de medición y tres repeticiones.
- Registro de motor, build, semilla, escena, cámara, resolución y ajustes.
- Métricas: CPU, GPU, simulación, navegación, RAM, VRAM, FPS, p50/p95/p99, 1% low, entidades activas y errores.
- Salida CSV/JSON y resumen Markdown. Lo no ejecutado se marca `NO MEDIDO`.
