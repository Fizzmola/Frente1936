# Frente 1936 · Perfil, progreso y estadísticas

Consulta: 16 de diciembre de 2026. Propuesta de diseño para Windows y multijugador doméstico posterior.

- **Hell Let Loose** acredita niveles de carrera y reconocimientos comunitarios en el juego original. Referencia para feedback pospartida. [Notas del estudio](https://store.steampowered.com/news/posts/?appgroupname=Hell+Let+Loose&appids=686810&enddate=1573663809&feed=steam_community_announcements) · [Logros de Steam, juego original](https://steamcommunity.com/stats/686810/achievements/)
- **Enlisted** permite desarrollar soldados y equiparlos. Frente 1936 toma la identidad de escuadra y sus especializaciones. La disponibilidad de equipo la decide el escenario, con la misma regla para humanos y bots. [Escuadras y especialistas](https://enlisted.net/en/about/squads/)
- **Running with Rifles** presenta el rango como parte de la vida de un soldado en una batalla más amplia. Puede inspirar un expediente personal y reconocimientos sin necesidad de cambiar de mapa. [Ficha](https://store.steampowered.com/app/270150/RUNNING_WITH_RIFLES/)

## Progresión propuesta

| Sistema | Primera versión | Ampliación y pruebas de integridad |
|---|---|---|
| Identidad | Perfil local por instalación con nombre visible editable e identificador estable. Entrada de invitado para probar rápido. | Varios perfiles en un PC y cuentas del servidor doméstico. El servidor vincula los permisos al identificador de cuenta. |
| Historial | Últimas partidas con fecha, modo, mapa, bando, rol, resultado y motivo de final. Vinculación con ID único de partida. | Filtro por rol, unidad y modo y exportación propia JSON. Mostrar las partidas personalizadas y pausadas con etiqueta adecuada. |
| Experiencia y rangos | Reducir a contribución medible de objetivos, defender, apoyar y completar. Los rangos son visuales y opcionales. | Umbrales transparentes y curva inicial corta. Medir si se entiende cómo avanzó el perfil y si el ritmo incentiva jugar el objetivo. |
| Especialización | Estadística separada por función, sin requisito de nivel. Enseñar una ayuda de rol antes de la partida. | Méritos por rol, reconocimiento de unidad y cosméticos coherentes con fecha y bando. El anfitrión puede fijar uniformes del escenario. |
| Medallas y cooperación | Condecoraciones genéricas de juego por apadrinar objetivos, asistir o reponer suministros de forma útil. | Si se representa una condecoración real, documentar periodo y contexto. Límite de reconocimientos recíprocos y registro por match. |
| Clasificación | Resumen personal y sugerencia de retos de cooperación. | Tabla privada por servidor y temporada configurable. Métricas por objetivo o función y tamaño de muestra. El anfitrión puede desactivarla. |

### Modelo, economía y consistencia

Mantener cuatro registros con esquema versionado: perfil, partida, contribución por función y premios emitidos. El resultado crea historial y estadísticas en una sola unidad de escritura. Cerrar la misma partida dos veces produce un único expediente. Una opción razonable es SQLite con transacciones y una clave única `namespace + match_id + profile_id`. Si la persistencia falla, conservar el resultado pendiente y reintentar de forma idempotente al restablecerse. Los guardados de partida son snapshots independientes del historial.

Conservar eventos de contribución con un identificador único y valor acotado. Por ejemplo, puntuar captura o defensa cuando cambió el estado del objetivo. Limitar acciones repetidas sin cambio de estado y evitar que el marcador premie abandonar el cometido para acumular bajas. Usar la misma curva de progreso en el cliente local, con un espacio de datos propio. El servidor de amigos decide su espacio de resultados. Un historial importado se identifica como local y se puede consultar fuera de la tabla del servidor.

El esquema de partida define los roles y el equipamiento válido por fecha, unidad y bando. El perfil se usa para experiencia visible, histograma de funciones y personalización compatible. Todos los participantes ven la misma disponibilidad. Incluir opción de exportar y borrar el perfil local, guardado configurable para invitado y recuperación de un archivo previo sin perder el historial nuevo.

### Pruebas

- Cerrar, repetir y volver a cargar una partida terminada. Debe existir un solo resultado y una sola concesión por evento.
- Cortar la escritura entre el resultado y el premio. Tras reabrir, el estado se recupera completo o queda listo para reintentar.
- Cambiar dos veces de soldado y de rol. Se atribuye cada contribución a la función activa sin doble conteo.
- Jugar como invitado y entrar con el mismo nombre en otra instalación. Los datos permanecen separados por ID.
- Usar dos niveles de perfil con el mismo preset. El menú de armas, vehículos y funciones debe coincidir.
- Desconectar y reconectar durante el cierre online. La cuenta del servidor recibe una sola progresión.
- Migrar un perfil antiguo, releerlo y restaurar una copia. Verificar compatibilidad y preservación de historial.

Referencia técnica: [SQLite, atomicidad de commit](https://www.sqlite.org/atomiccommit.html) · [Propiedades transaccionales](https://www.sqlite.org/transactional.html).
