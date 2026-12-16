# Rendimiento

**No hay mediciones.** Ninguna cifra de este documento es un resultado.

Meta: 60 FPS (16,67 ms) a 1440p en el PC del usuario con una batalla representativa, primero 32 contra 32 y después 50 contra 50. 100 contra 100 es el objetivo avanzado. 250 y 500 por bando son exploratorios y no condicionan ninguna fase.

El rendimiento se mide junto a la calidad de la IA (TECHNICAL_DESIGN.md, sección 6): ganar fotogramas con bots peores no cuenta como mejora.

Requisitos que debe cubrir el protocolo (F00-002):

- Casos separados: renderizado, estado y navegación, IA de juego, y partida representativa. El primero no valida una batalla.
- Entidades totales: 20, 64, 100 y 200; después 500 y 1.000 solo como exploración.
- Punto de partida: 15 s de calentamiento, 60 s de medición y tres repeticiones.
- Registro de motor, build, semilla, escena, cámara, resolución y ajustes.
- Métricas: CPU, GPU, simulación, navegación, RAM, VRAM, FPS, p50/p95/p99, 1% low, entidades activas y errores.
- Salida CSV/JSON y resumen Markdown. Lo no ejecutado se marca `NO MEDIDO`.
