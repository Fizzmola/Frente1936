# Bandera y cañón del castillo, y Asalto por sectores en Arén grande (25-12-2026)

Rama `task/pista-avion-tanque`. Lo pidió el usuario.

![El cañón en el borde del castillo, por fuera, por dentro y su impacto](../img/canon_castillo.jpg)

## Qué hay

- **Bandera en el castillo**, la séptima de `aren_grande`. Quien la tiene, tiene el cañón. Al perderla, el cañón cambia de bando, echa a quien lo usa y sale un aviso.
- **Cañón** en el borde sur, mirando al pueblo. Se elige al desplegar o se sube con [E]. Dos puestos: apuntador y cargador; sin cargador tarda 7 s en vez de 4,5. Lleva 24 proyectiles y se repone solo. No se mueve del sitio y se puede destruir. La IA lo atiende, y los tanques le tiran.
- **Tiro curvo**, de 75 m/s: a 150 m/s, el borde del cerro tapaba dos tercios del pueblo. Desde el punto elegido alcanza cerca del 60 % de las calles y plazas muestreadas, más la Entrada y la Báscula. No llega a todas: la Iglesia y la Plaza Mayor quedan tapadas por las casas en su centro.
- **Asalto por sectores** (`aren_grande_ofensiva`): la República defiende. De uno en uno: Báscula, Entrada, Colegio, Iglesia, Plaza Mayor, Castillo y Sobrecastell. Diez minutos por sector y 215 refuerzos contra 310. Lo genera `tools/asalto_aren.py`; hay que volver a ejecutarlo si cambia `aren_grande`.
- El modo «Ofensiva» se llama ahora «Asalto por sectores» en todos los mapas.

## Equilibrio

Batallas completas sin jugador, 32 contra 32, con el cañón en su sitio definitivo:

| Mapa | Batallas | República | Nacionales | Empate |
|---|---|---|---|---|
| Asalto por sectores (semillas 101–116) | 16 | 8 | 8 | 0 |
| Conquista en `aren_grande` (101–116 y 201–216) | 32 | 16 | 15 | 1 |

En Conquista, con los refuerzos anteriores (330 y 270) el cañón daba 13–3 a la República. Ahora son 315 y 285, elegidos con esas mismas semillas. En el asalto, los ataques fallidos se paran sobre todo en el Colegio y la Iglesia.

## Comprobado

- Serie completa del núcleo, 464/464, con `CanonTests` nueva. Guardado en versión 26.
- Compila con Unity 6000.7.1f1. Revisión guiada en el ejecutable: `Frente1936.exe -combate CARPETA -canon`.
- 2560 × 1440, Alta, Radeon 860M integrada, ocho cámaras fijas, una medida: 40 FPS de media, igual que antes de este cambio. No llega a 60; 11 en la vista de todo el valle.

## Límites

- **Sin jugarlo a mano**, sin mirar el menú principal con el nombre nuevo y sin compilar con 6000.3.23f1.
- El borde está en cuesta y el cañón queda inclinado con el terreno.
- El cañón del castillo es **inventado**; el modelo es genérico. Ver [ASSET_LICENSES.md](../ASSET_LICENSES.md).
