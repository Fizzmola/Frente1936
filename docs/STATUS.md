# Estado

<!-- AUTO -->
- Actualizado: 2026-12-16T16:36:40+01:00
- Rama de trabajo: `task/F00-005-plan-maestro`
- Tarea: F00-005 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A07, F00-005
- Bloqueadas: F00-A05, F00-A06, F01-004, F01-001
- Última sincronización conocida: NO sincronizado: sin acceso a GitHub desde la sesión de arranque
<!-- /AUTO -->

## Realidad del proyecto

- No hay motor instalado ni elegido, ni código de juego, ni mediciones.
- El hardware indicado por el usuario es una RTX 4080, 32 GB de RAM y un procesador AMD de modelo desconocido. Está **sin comprobar**: la sesión de arranque se ejecutó en un Linux remoto sin acceso al PC. `SETUP.bat` lo registrará en `docs/LOCAL_ENVIRONMENT.md`.
- No consta ningún proyecto previo en la carpeta de trabajo. No se ha podido mirar el PC; el mod de HOI4 no se ha tocado.
- La campaña estratégica está excluida.
- Segundo intento de acceso al PC y a GitHub (2026-12-16): sin éxito. Siguen pendientes F00-A05 y F00-A06.

## Siguiente fase

Núcleo de simulación sin gráficos hasta una Conquista 10 contra 10 autónoma (F01-004 y F02-001 a F02-004). En paralelo, protocolo de benchmark y propuesta de motor. Se retiró F01-003: lo cubre el núcleo.

## Primer candidato provisional: Unity

No es una elección de motor. Motivos para medirlo antes (consulta: 2026-12-16):

- Experiencia .NET del usuario.
- Unity Personal es gratuito hasta 200.000 USD de ingresos y financiación: <https://unity.com/products/pricing-updates>
- Su documentación incluye un conjunto ECS en Unity 6.3 LTS: <https://docs.unity3d.com/Manual/ECSFeature.html>

Riesgo: no hay ninguna medida propia. Unreal y Godot siguen como alternativas `NO MEDIDO`. Lo concreta F00-004.
