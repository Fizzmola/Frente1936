# Frente 1936 · Offline, LAN y servidor doméstico

Consulta: 16 de diciembre de 2026. Propuesta de diseño y pruebas. El juego offline debe arrancar sin acceder a Internet. Para alojar partidas entre amigos se prevén opciones de coste adicional cero, sujetas al router, operador y red disponible.

## Fases de despliegue

| Fase | Experiencia | Dependencia de red y condición de avance |
|---|---|---|
| 0 · Offline | La sesión local usa la simulación de autoridad dentro del proceso. El jugador y los bots emiten intenciones iguales. Guardados y perfiles locales. | Sin autenticación externa ni servicios. La simulación se puede inspeccionar, guardar y cargar sin el cliente de presentación. |
| 1 · LAN o anfitrión integrado | Crear partida y unir por IP local. Descubrimiento LAN posterior. El anfitrión juega y ejecuta la simulación. | Dos clientes y el anfitrión prueban una partida con bots. Validar desconexión, reinstalación del mapa y parada limpia. |
| 2 · Dedicado en casa | Binario headless, configuración de mapa, password e invitaciones locales. Logs y guardado en el PC del anfitrión. | Practicar arranque, guardado, copia de seguridad y recuperación. Probar en LAN antes del acceso por Internet. |
| 3 · Internet privado | IP pública autorizada por el operador, IPv6 compatible entre participantes o red privada superpuesta gratuita. | Revisar firewall, RTT, pérdida, capacidad de subida y conexión directa o relé. El menú admite conexión sin directorio central del juego. |
| 4 · Funciones de sesión | Cuenta y roles persistentes, votación/rotación, reconexión asistida y voz por canal. | Separar cada función mediante métricas y presupuesto por sesión. Probar cooperativo antes de PvP con grupos mayores. |

Fuentes de patrones: [Godot: multiplayer de alto nivel y UDP](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html) · [Epic: MassGameplay](https://dev.epicgames.com/documentation/en-us/unreal-engine/overview-of-mass-gameplay-in-unreal-engine) · [Battlefield Portal y plazas IA](https://forums.ea.com/blog/battlefield-game-info-hub-en/battlefield-briefing-welcome-to-battlefield-portal/6767124) · [Arma 3: optimización de misiones](https://community.bistudio.com/wiki/Mission_Optimisation).

## Simulación autoritativa

El anfitrión o servidor valida las reglas, mueve a los bots, resuelve interacción con objetos, asigna tickets, registra resultados y administra puestos. El cliente envia intenciones con número de secuencia. Presentación por interpolación de estados y predicción para movimiento local si se mide una mejora. Filtrar relevancia por visibilidad de juego, proximidad, grupo y objetivo. Replicar solamente datos permitidos al cliente donde corresponda. Un jugador nuevo recibe configuración, versión, reloj, instantánea validada y actualizaciones posteriores desde un punto consistente.

Eventos críticos como cambios de dueño, de controlador y de fase necesitan entrega ordenada o confirmada. El estado frecuente mide tolerancia a paquetes ausentes y puede sustituir una actualización anterior por la nueva. Compartir datos de fondo de escuadra y sector antes de individualizar agentes lejanos. El servidor sigue simulando sus efectos según las reglas. Versionar protocolo y contenido, limitar tamaño de mensajes y resolver incompatibilidades en el menú de entrada.

### Relevo y reconexión

| Caso | Resultado propuesto | Prueba |
|---|---|---|
| Persona se incorpora con relleno de IA | El servidor elige una plaza permitida en intervalo de incorporación o reaparece en oleada. Transfiere control conservando entidad y estado cuando proceda. | Dos personas intentan la misma plaza. Solo una obtiene control. |
| Persona se desconecta | El bot toma control con versión de propietario nueva. Conserva posición, estado y participación. | Cortar red en mitad de un cambio de objetivo. La escuadra sigue jugando. |
| Persona reconecta | Sesión con plazo de reserva inicial de 60 s, configurable. Recupera su entidad si sigue disponible o reentra por una plaza compatible. | Reconectar antes y después del plazo y después de que la entidad deje de estar activa. |
| PC anfitrión se apaga | Cierra la sesión. Un checkpoint versionado permite recuperar la batalla compatible. | Apagado durante guardado, reinicio, recuperación de copia local y ausencia de duplicado de progreso. |
| Arranque en mitad de fase | Cliente recibe estado y contenido compatible antes de ceder control. | Entrada durante cambios de reloj, dueño o escena y bajo pérdida de paquetes. |

Mantener un archivo de configuración comentado, mapa y preset inicial, límites de plazas, lista de administradores y rotación. La sala muestra latencia, humanos, bots, modo, versión y si hay contraseña. Para la votación opcional al cierre, el anfitrión define menú y quórum con desempate por orden de rotación. Grabar configuración, escena, perfiles autorizados y snapshot en disco. La migración de anfitrión durante una partida exige transferir autoridad y consistencia y se deja en P3.

### Acceso desde casa

| Situación | Opción a estudiar | Limitación real |
|---|---|---|
| LAN | Conexión por IP local y puerto del juego con permiso de firewall para red privada | El descubrimiento puede no cruzar subredes. La conexión manual cubre esa situación. |
| IPv4 pública accesible | Una regla de entrada para el puerto requerido del juego, identidad local, lista de acceso e invitación | La dirección puede cambiar. Comprobar firewall del sistema y operador con una prueba desde otra red. |
| CG-NAT o router no gestionable | Red privada superpuesta opcional o IPv6 con permisos y conectividad en ambos extremos | 100.64.0.0/10 es espacio reservado para redes de operadores y una pista de CG-NAT. Con CG-NAT, el reenvío en el router doméstico requiere además que el operador resuelva el acceso entrante, o usar otra ruta. |
| Red privada superpuesta | Tailscale anuncia Personal gratuito para hasta seis usuarios por tailnet a la fecha de consulta. Usarlo como opción externa para grupos pequeños | Requiere su servicio y clientes. Los enlaces por relé pueden tener mayor latencia. Revisar condiciones vigentes y si la sesión logra enlace directo. |
| Internet público para un grupo grande | Medir primero la subida y revisar alternativas del operador sin compromiso de coste | La solución para una instalación concreta depende de la red. El juego mantiene LAN e IP directa como rutas base. |

[RFC 6598](https://datatracker.ietf.org/doc/rfc6598/) · [Planes gratuitos de Tailscale](https://tailscale.com/docs/account/manage-plans/free-plans-discounts) · [Conexiones directas y por relé](https://tailscale.com/docs/reference/connection-types).

El dedicado inicial guarda datos en el PC anfitrión. Para privados, crear invitaciones revocables, validar versión antes de conceder control y aplicar roles de jugador, moderador, administrador y, en fase posterior, director. Limitar intentos de autenticación y usar un transporte autenticado y cifrado para credenciales. Si se implementan contraseñas de cuenta, almacenar hashes mediante una biblioteca mantenida con Argon2id. Las credenciales y los tokens quedan fuera de los registros. Restringir la interfaz administrativa a local o red privada. [OWASP: almacenamiento de contraseñas](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) · [OWASP: control de acceso](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html).

### Cálculo de carga y plan de pruebas

Presupuesto ilustrativo: 80 entidades relevantes por cliente, 12 actualizaciones por segundo y 24 bytes útiles por delta dan 23.040 B/s, alrededor de 0,184 Mbit/s por cliente de subida útil. Para seis clientes remotos son 1,106 Mbit/s antes de cabeceras, picos de snapshot inicial, reenvíos, control y voz. Los 80 estados y su tamaño son hipótesis, no una predicción del ancho de banda del juego. Verificar p95 y picos de bytes con 2, 4, 6 y luego 8 clientes si las dos capas anteriores son estables.

- Simular RTT de 30, 80 y 150 ms, pérdida de 0–3 %, fluctuaciones e incorporación simultánea. Registrar tiempos de supervivencia del tick, congelaciones de cliente, saturación, latencia de traspaso y desincronizaciones visibles.
- Comparar equipo jugable y dedicado en el mismo PC. Ventana inicial de simulación de 20–30 Hz a validar. A 30 Hz hay 33,3 ms por tick. Reservar margen para picos y mantener un reporte del p95 de CPU distinto al frame time del cliente.
- Implementar texto y señales con una acción por tecla antes de voz. La propuesta posterior es pulsar para hablar, con proximidad, escuadra y mando, permisos, silencio individual y controles de volumen. La voz requiere presupuesto de subida y pruebas de degradación.
- Probar copias offline de claves de partida y perfiles sin contaminar la clasificación doméstica. Confirmar que cerrar el acceso a Internet conserva partida offline, guardado local y acceso por LAN.
