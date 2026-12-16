# ADR 0003: núcleo de simulación en C# independiente del motor

- **Fecha:** 2026-12-16
- **Estado:** aprobada por el usuario como PROVISIONAL, hasta confirmar el motor. Se revisa con las mediciones de F02 y la elección de motor

## Motivo

La prioridad es una IA que se pueda probar muchas veces sin abrir un motor ni mirar la pantalla. Un núcleo separado permite ejecutar batallas completas con `dotnet test`, y es el mismo que necesitará un servidor dedicado.

## Alternativas

| Opción | A favor | En contra |
|---|---|---|
| **Núcleo C# propio** | Pruebas automáticas desde ya; sirve en Unity y Godot C#; servidor sin gráficos; experiencia .NET del usuario | Hay que conectar física y navegación del motor; en Unreal habría que reescribirlo |
| ECS del motor desde el inicio | Mejor techo de rendimiento previsible | Obliga a elegir motor antes de medir; pruebas más lentas |
| Objetos del motor | Primer resultado visual rápido | Mezcla reglas y gráficos; complica servidor y pruebas |

## Riesgos y salida

- **Rendimiento:** no hay medidas. Si el núcleo no alcanza 100 contra 100 con margen, se migran los puntos costosos, no todo.
- **Dos mundos:** la cobertura y los obstáculos del núcleo deben coincidir con el escenario visible. Se generarán desde la misma fuente.
- **Compatibilidad:** usar .NET Standard 2.1 y evitar dependencias, para poder cargarlo en el motor elegido.
- **Unreal:** si se elige, este ADR se invalida. Escenarios, métricas y diseño se conservan.
