# 11 · Generación procedural

**Conclusión:** reforzar los generadores propios con fichas de datos. No adoptar un generador ajeno.

| Generador | Licencia | Lo mejor | Lo que falta para Aragón |
|---|---|---|---|
| `tools/blender/casa_aragonesa.py` (nuestro) | Propio | Piezas y colisiones hechas para el juego | Las medidas están en el código |
| osm_building_grammar | Apache-2.0 | Cálculo separado de Blender: se prueba sin abrirlo | Solana, soportal, alero, mampostería |
| Zone Interdite | Sin licencia | Fichas de casa y piezas con nombre | Solo idea |
| sketch3d | MIT | Guarda el motivo de cada decisión | Demasiado grande |
| Terrakiln | MIT | Paquete de estilo mediterráneo | Ciudades actuales |
| AuraLite | Apache-2.0 | Caminos y ríos por pendiente | Paisaje genérico, URP |
| Buildify | Gratis, sin vender derivados | Rápido para bloques | Bloques urbanos modernos |

## Ficha de casa propuesta (RX-024)

```json
{
  "id": "casa_medianera_03",
  "huella": [[0,0],[6.2,0],[6.2,9.5],[0,9.5]],
  "plantas": [{"alto": 2.6, "uso": "cuadra"}, {"alto": 2.5}, {"alto": 2.0, "solana": true}],
  "cubierta": {"tipo": "dos_aguas", "pendiente": 18, "alero": 0.6, "teja": "arabe"},
  "muros": {"base": "mamposteria", "alto_base": 1.1, "resto": "revoco_aren"},
  "huecos": [{"planta": 0, "tipo": "porton", "x": 1.4, "ancho": 1.6, "dintel": "arco"}],
  "medianeras": ["izquierda", "derecha"]
}
```

Las medidas son un ejemplo de formato, no datos históricos.

## Reglas

1. El guion y la ficha son el original; el FBX es un resultado.
2. Semilla fija: la misma ficha da siempre la misma malla.
3. El cálculo de la forma no importa Blender, y así tiene pruebas en segundos.
4. Cada casa sale con colisión, puertas y tres niveles de detalle.
5. El generador no toca edificios ya aprobados.

Blender no está instalado en el portátil. La generación debe hacerse en el sobremesa.
