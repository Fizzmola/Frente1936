# Preparación de Belchite

Belchite empieza cuando la primera batalla sea jugable en Unity. Aquí está lo que ya se puede dejar listo. Las fuentes y los pasos están en [el dossier](research/2026-12-16-codex/documentos/HISTORICAL_RESOURCES.md).

## Hecho

- **Inventario:** `data/belchite/inventory.json`, con 9 fuentes del dossier. Ninguna está aprobada como recurso. Las pruebas impiden aprobar una sin licencia, evidencia de derechos, atribución y fecha.
- **Formato del mapa:** calles, casas, tapias, sectores y fases se escriben en un `.scenario`.
- **Combate en calles:** la IA juega un pueblo abstracto sin atascarse más que en campo abierto (`village_32`).

## Confianza de cada elemento

| Nivel | Significado |
|---|---|
| A | Dos indicios compatibles o una medida con origen claro |
| B | Una fuente clara, o reconstrucción con la duda escrita |
| C | Inventado para jugar |

## Antes de dibujar el mapa

1. Comprobar si el fotoplano de 1927 cubre el pueblo y con qué licencia. Condiciona todo lo demás.
2. Elegir el día o los días dentro del 24 de agosto al 6 de septiembre de 1937. **Decisión del usuario.**
3. Elegir el recorte. Propuesta del dossier: San Martín de Tours como referencia, tres sectores y entre 350 y 500 m de lado. **Decisión del usuario.**

## Lo que le falta al juego

- Entrar en edificios y combatir en varias plantas: el núcleo es plano.
- Edificios que no estén alineados con los ejes.
- Daños en el terreno.
