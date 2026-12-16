# ADR 0004: Unity es el primer motor que se mide

- **Fecha:** 2026-12-16
- **Estado:** candidato aprobado por el usuario. **No es la elección definitiva**: depende de las mediciones

| | Unity 6.3 LTS | Unreal 5.8 | Godot 4 |
|---|---|---|---|
| Núcleo C# | Se reutiliza | Habría que reescribirlo en C++ | Se reutiliza en su versión .NET |
| Coste | Gratis hasta 200.000 USD anuales | Gratis; 5 % a partir de 1 millón USD | Gratis, licencia MIT |
| Muchos personajes | ECS y Entities Graphics oficiales | MassEntity; varios complementos siguen experimentales | MultiMesh, sin descarte individual fuera de cámara |
| Soporte | Hasta diciembre de 2027 | Sin versión LTS comprobada | Sin comprobar |
| Rendimiento en el PC | NO MEDIDO | NO MEDIDO | NO MEDIDO |

## Qué instalar

Es un paso manual y gratuito, con licencia Personal:

1. Unity Hub, desde <https://unity.com/download>.
2. En el Hub, la última revisión de **Unity 6.3 LTS (6000.3)**. La primera build usa Mono y no necesita módulos adicionales.
3. `RESUME.bat F01-001`.

El tamaño de la descarga no se ha comprobado; el Hub lo muestra antes de instalar.

## Cuándo se cambia

- Si no mantiene 60 FPS a 1440p con 32 contra 32 tras optimizar lo razonable, se mide Godot con el mismo núcleo.
- Unreal solo se reconsidera si ambos fallan, porque invalida el núcleo C#.

Fuentes, consultadas el 2026-12-16: <https://unity.com/releases>, <https://unity.com/products/pricing-updates>, <https://docs.unity3d.com/Manual/ECSFeature.html>, <https://www.unrealengine.com/en-US/games>, <https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html>. La licencia de Godot y su soporte de C# son conocimiento general, sin consultar hoy.
