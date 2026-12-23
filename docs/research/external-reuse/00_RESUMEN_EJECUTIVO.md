# 00 · Resumen ejecutivo

Investigación del 23 de diciembre de 2026 para Frente 1936. No se ha cambiado el juego, no se ha importado ningún recurso y no se ha ejecutado código externo.

## En pocas palabras

**Frente 1936 ya supera en casi todo a los proyectos abiertos encontrados. No hay que sustituir ningún sistema.** Lo que falta son piezas concretas, y varias están resueltas en proyectos con licencia libre.

El mayor riesgo no es técnico: hay más de 160 commits y unas 25 ramas sin integrar, y casi nada se ha visto en Unity.

## Tres hallazgos en nuestro propio código

1. **Los sanitarios de la IA no pueden reanimar.** `CanRevive` lo impide a propósito a cualquier bot. Arreglarlo es una tarea pequeña.
2. **Los soldados se deforman en el procesador.** El proyecto tiene la deformación en la gráfica desactivada, y los soldados son justo lo que más frena el juego. Probarlo es cambiar un ajuste y medir; la mejora no está garantizada.
3. **El juego usa el canal gráfico antiguo de Unity.** Casi todo lo que se publica hoy es para URP y no se puede enchufar sin reescribirlo. Unity lo mantiene al menos durante la versión 6.7 LTS, así que no corre prisa.

## Los mejores proyectos

| Puntos | Proyecto | Licencia | Para qué |
|---|---|---|---|
| 88 | [trotor/no-mans-forest](https://github.com/trotor/no-mans-forest) | Código MIT | Reanimación por sanitarios bot, estados de alerta, detección acumulada, evacuación, peinado y contraataque. |
| 84 | [RevenantX/LiteNetLib](https://github.com/RevenantX/LiteNetLib) | MIT. | Candidata al transporte de la LAN (F12). |
| 75 | [p-schulz/osm_building_grammar](https://github.com/p-schulz/osm_building_grammar) | Apache-2.0: conservar avisos y señalar cambios. | Comparar su cálculo de cubiertas y huecos con tools/blender/casa_aragonesa.py. |
| 74 | [alpershin/unity-vat-baker](https://github.com/alpershin/unity-vat-baker) | MIT (LICENSE.md con avisos adicionales | Soldados lejanos si las medidas lo justifican. |
| 72 | [chenjd/Render-Crowd-Of-Animated-Characters](https://github.com/chenjd/Render-Crowd-Of-Animated-Characters) | MIT. | Punto de partida compatible con nuestro canal. |
| 70 | [sinanata/unity-mesh-fracture](https://github.com/sinanata/unity-mesh-fracture) | MIT. | Trozos al romper muros y vallas de Simulation.Breakables. |

Puntuación de 0 a 100: utilidad 25, calidad 15, compatibilidad 15, facilidad 10, licencia 15, rendimiento 10, arte 5 y documentación 5. Es un juicio razonado tras leer el código, no una medida.

## Qué se puede aprovechar

| Área | Qué | Licencia | Tarea |
|---|---|---|---|
| IA | Reglas de sanitarios, alerta, percepción gradual y ruido | MIT | RX-003, 010, 011, 012 |
| Rendimiento | Animación horneada para soldados lejanos | MIT | RX-014, solo si hace falta |
| Edificios | Cálculo de casas separado de Blender | Apache-2.0 | RX-024 |
| Sonido | Pasos grabados | CC0 | RX-016 |
| Texturas | Teja, desconchados y barro | CC0 | RX-025 |
| Camión | Modelo GAZ-AA | CC BY | RX-027 |
| Red futura | LiteNetLib | MIT | RX-040 |

## Qué no se debe usar

- **Wire and Rifles, Zone Interdite, fsharp-of-duty y Project Frontline** no tienen licencia: solo ideas.
- **Never Retreat** dice MIT, pero su origen solo autorizó uso no comercial.
- **ET: Legacy** es GPL y obligaría a publicar todo el juego con esa licencia.
- **Recursos de Asset Store, Mixamo y Sonniss** no pueden estar en un repositorio público, aunque sean gratuitos.
- **Varios modelos de Frontline 1944** están mal etiquetados: uno es no comercial y otros salen de juegos.

No existe un Mauser español libre entre lo encontrado. Conviene seguir con modelos propios.

## Qué hacer, en orden

| Orden | Tarea | Por qué |
|---|---|---|
| 1 | **RX-001** Ver la candidata en Unity y fijar una sola base | Todo lo demás depende de ello |
| 2 | **RX-002** Medir la deformación en la gráfica | Un ajuste; puede evitar una tarea grande |
| 3 | **RX-003** Sanitarios bot que reaniman | Pequeña y muy visible |
| 4 | **RX-015 y RX-016** Confirmar el sonido y poner pasos grabados | Cierra un fallo que has señalado |
| 5 | **RX-010 a RX-012** Percepción, alerta y ruido | El mayor salto de credibilidad de la IA |

Plan completo en [20](20_PLAN_DE_IMPLEMENTACION.md), con 29 tareas listas para encargar en [21](21_TAREAS_CLAUDE_CODEX.md).

## Qué no se ha comprobado

- No se ha ejecutado ninguna prueba, compilación ni partida. El portátil no tiene .NET 10 y no es el equipo de referencia.
- No se conoce el rendimiento actual en el equipo de referencia tras los últimos cambios gráficos.
- Quedan sin confirmar en su fuente las condiciones de CMU Mocap, Mixamo y Sonniss. Ninguno se recomienda.

## Guía de los informes

| Para | Leer |
|---|---|
| Decidir | Este archivo, [20](20_PLAN_DE_IMPLEMENTACION.md) y [25](25_CONCLUSIONES.md) |
| Encargar una tarea | [21](21_TAREAS_CLAUDE_CODEX.md) o `implementation_backlog.json` |
| Usar un recurso | [19](19_LICENCIAS_Y_PROCEDENCIA.md) y `assets.json` |
| Conocer nuestro estado | [01](01_ESTADO_ACTUAL_FRENTE1936.md) |
| Continuar la investigación | [README](README.md) |
