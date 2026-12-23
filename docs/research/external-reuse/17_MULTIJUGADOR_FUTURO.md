# 17 · Multijugador futuro

**Conclusión:** no empezar ahora. Cuando toque, LiteNetLib como transporte y el núcleo actual como servidor. Amplía los fundamentos de [TECHNICAL_DESIGN](../../TECHNICAL_DESIGN.md).

## Por qué LiteNetLib

| Opción | Licencia | Encaje |
|---|---|---|
| **LiteNetLib** | MIT | Compila para netstandard2.1, igual que `Frente.Core`. Funciona en Unity y en un servidor .NET sin Unity |
| FishNet | Apache-2.0 según GitHub | Sincroniza objetos de Unity. Nuestro estado está fuera del motor |
| Mirror | MIT | Igual que FishNet |
| MemoryPack | MIT | Solo si `StateCodec` resulta grande o lento para instantáneas |

Todas son gratuitas y ninguna exige un servicio externo.

## Lo que ya ayuda

`Intent` común para humano e IA, `PlayerSeat`, identificadores estables, pasos fijos, estado serializable y huella de control. Es la parte difícil de añadir después.

## Etapas

1. **Dos procesos en un PC** (RX-040): el cliente envía intenciones, el servidor simula a 20 Hz y devuelve estado.
2. **LAN**: interpolación entre instantáneas y predicción del propio movimiento.
3. **Cooperativo contra bots**: hasta cuatro personas; al desconectar, el bot recupera al soldado.
4. **Enfrentamiento entre jugadores**: compensación de retardo y visibilidad filtrada en el servidor.
5. **Servidor dedicado** en el PC del usuario, con el proyecto Headless como base.

## Orden interno recomendado

Sale de cómo separa los problemas fsharp-of-duty: primero un único paso de movimiento compartido, luego acuse de entradas, después reloj suavizado e interpolación, y al final la compensación. Su código no tiene licencia; solo se sigue el orden.

## Presupuesto de datos

Estimación propia: 64 soldados a 24 bytes por instantánea y 20 veces por segundo son unos 31 KB/s por cliente antes de comprimir ni enviar solo cambios. Cabe de sobra en una red doméstica.
