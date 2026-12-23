# F03-040 · Candidata: Vega en Ofensiva, combate y dos armas

Fecha: 19-12-2026. Rama: `task/F03-040-candidata-enlisted`, desde `286da36`. Coste añadido: **0 €**. Etiqueta del menú: **Alfa 0.5.0 · CANDIDATA F03-040 · Vega en Ofensiva · carabina de palanca y escopeta · escuadras: conmigo y cubríos**. Carpeta para abrir: `C:\Users\<usuario>\Documents\Frente1936-vega\game`.

La referencia es Enlisted como modelo de diseño, no como fuente de recursos. Todo lo nuevo es código propio o grabaciones CC0 registradas.

## 1. Vega

![Planta de la Vega en Ofensiva](../img/vega_planta_f03040.png)

- **Una batalla de principio a fin.** Nueva **Ofensiva** de tres fases en orden: **Era → Plaza → Huerta**. Es lo que abre el botón JUGAR del menú. Cada fase tomada da refuerzos al atacante y acerca las dos bases al siguiente objetivo. Duran 6 minutos por fase.
- **Trazado compartido.** `vega_layout.inc` lo usan la Conquista (`pueblo_de_la_vega.scenario`) y la Ofensiva (`pueblo_de_la_vega_ofensiva.scenario`). Arén no cambia.
- **Menos estorbos:**
  - Se quitan 4 casas sueltas (borde norte, este y sureste) y la cobertura que tapaba la boca del pasaje del patio.
  - De 26 casas huecas se pasa a 22, y **10 quedan como fachadas cerradas**. Solo se entra en las que tienen función: iglesia, ayuntamiento, casa de labor, escuela, puesto de socorro, las dos casas de la era, la fachada oeste y las dos casas que cierran la Plaza por el este.
- **Llegada y bajada.** La calle de la era guía a la Plaza entre fachadas. La Ronda baja a la Huerta y el atajo peatonal sigue por el patio y la casa de labor. Al final de la Ronda se retira el vallado sur de la Huerta para que el camión tenga sitio para girar.
- **Arreglo del núcleo encontrado al probar.** Nadie aparece dentro de una casa: con fachadas cerradas, algunos defensores reaparecían dentro y no podían salir, con un atasco del 30 %. Tras el arreglo, el atasco vuelve al 12–15 %.

## 2. Combate

- **Mira libre:** con el arma encarada, cualquier mano que quede delante del ojo y a menos de 5° bajo la línea de mira se baja. Vale para todas las armas.
- **Encarar según el arma:** la pistola tarda 0,11 s; el subfusil y la palanca, 0,13 s; el fusil, 0,15 s; la escopeta y el fusil ametrallador, 0,2 s.
- **Respuesta al disparar:** un golpe breve del campo de visión, proporcional a la patada de cada arma, además del retroceso de F03-036.
- **Hitmarker:** siempre en el centro, y solo si la vida del blanco bajó de verdad respecto al fotograma anterior, o si murió.
- **Escuadra:**
  - Orden nueva **«Cubríos aquí» (U)**: la escuadra se queda en el punto del jefe, en los puestos que cubren hacia donde mira, durante 90 s o hasta que dé otra orden.
  - Al **seguir** (T) o al **cubrirse**, los bots con amenaza buscan cobertura junto a su puesto. Antes, al seguir, la ignoraban.
  - **Al sector** (F) sigue llevando la escuadra a atacar o defender ese objetivo.

## 3. Armas

| Arma | Clase | Forma de jugar | Mira | Sonido |
|---|---|---|---|---|
| **Carabina de palanca** | Fusilero (elegible) | 7 balas, el doble de cadencia que el cerrojo (0,75 s), menos daño (35–62) y recarga de 3,5 s | Alza abierta y punto, a la misma altura | Winchester 1894 grabado; palanca y cartuchos |
| **Escopeta de corredera** | Asalto (elegible) | 8 perdigones de 9–16; daño pleno hasta 8 m y 30 % desde 30 m; 5 cartuchos y 4,5 s de recarga | Banda del cañón y punto de latón | Winchester Model 12 grabado; corredera y cartuchos |

- Se eligen en el **despliegue**, con «Arma» bajo la clase. Se aplica al tomar un soldado o al reaparecer, nunca a mitad de una vida, para que no sirva para rellenar munición.
- Uno de cada cuatro fusileros bot lleva la carabina. **La escopeta es solo del jugador:** con ella, los bots cruzaban calles al descubierto y el Pueblo de pruebas superaba el límite de exposición (83,7 por mil frente a 80).
- **Mezcla en tres planos:** tu disparo va sin espacializar y al frente. Los tiros a menos de 30 m usan la toma cercana. Más allá de 80 m, la batalla suena más baja y con un máximo de 3 disparos cada 0,12 s.
- Licencias y hashes en [ASSET_LICENSES.md](../ASSET_LICENSES.md).

## Pruebas al final

- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**.
- `dotnet test tests/Frente.Core.Tests` → **168/168**. Las seis dirigidas nuevas están en `CandidateTests.cs`:
  - **Recorridos:** fases Era, Plaza y Huerta en orden; camino desde las dos bases de cada fase a su objetivo; el camión llega a la Huerta; ninguna aparición dentro de casas; ningún paso interior en una casa cerrada.
  - **Disparo y daño:** con la escopeta, a 6 m entran al menos 4 perdigones y 60 de daño, y a 40 m menos de un tercio. La carabina hace 35–62 a 30 m. El arma elegida se conserva al guardar y la partida continúa idéntica.
  - **Escuadra:** «Cubríos aquí» mantiene a la mitad o más a menos de 20 m del punto durante 30 s, y «plan general» la libera. Esta prueba encontró y corrigió que «plan general» no quitaba la orden en el acto.
- **Muestra corta sin interfaz**, semillas 57–59:
  - Conquista: 2–1, atasco 13, 15 y 12 %.
  - Ofensiva: 1–2, atasco 15, 12 y 14 %.
  - Las seis terminan con motivo.
- **No comprobado:** Play, el aspecto de los modelos nuevos, la mezcla real y la sensación de encarar.

## Ruta corta en Unity

1. Abre `C:\Users\<usuario>\Documents\Frente1936-vega\game` en Unity 6000.3.23f1. El menú debe mostrar la etiqueta **Alfa 0.5.0 · CANDIDATA F03-040**.
2. **Mapa:** pulsa JUGAR, que abre la Ofensiva de la Vega. Sigue la llegada por la era hasta la Plaza (F6) y comprueba que la iglesia y el ayuntamiento se reconocen. Baja por el atajo (F10) hasta la Huerta. Los objetivos van en orden y el frente avanza.
3. **Armas:** en el despliegue, elige Asalto y «Arma: Escopeta de corredera». Dispara en un patio a 5 m y luego a 30 m. Repite con Fusilero y la carabina de palanca: cadencia rápida y la palanca en la mano. Encara con las dos: la mano no debe tapar el punto de mira.
4. **Combate:** el hitmarker sale en el centro solo al herir. Comprueba que tu disparo se oye por delante de los cercanos y que, al fondo de la Plaza, la batalla suena más baja.
5. **Escuadra:** como jefe (★), pulsa **T** (conmigo) y avanza bajo fuego; luego **U** (cubríos aquí) junto a una tapia. Comprueba que se protegen y no vuelven a su sector. **Y** devuelve al plan.
6. **Audio:** compara con la Conquista de la Vega en el menú de partida personalizada.
