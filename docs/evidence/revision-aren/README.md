# Arén (Real): edificios que faltaban (23-12-2026)

Rama `fix/revision-aren-real`, desde `b7fe5a4`. **Unity no se ha abierto.**

![Manzanas numeradas](manzanas-numeradas.png)

El mismo plano [sobre la ortofoto](manzanas-sobre-ortofoto.jpg) (PNOA, CC BY 4.0 ign.es) y la [lista por manzana](manzanas.md).

## Referencias, consultadas el 23-12-2026

- **Catastro INSPIRE** (Dirección General del Catastro), edificios y partes: 529 partes tocan el mapa.
- **Ortofoto PNOA** de máxima actualidad y **vuelo americano 1956–1957**, IGN, CC BY 4.0. El de 1956 no tiene detalle para fechar casa por casa: solo distingue manzanas de huertos.
- **Huellas del IGN** a través de Overture Maps (ODbL).

## Qué fallaba

| Tipo | Qué | Cuántos | Ahora |
|---|---|---|---|
| Omitido | El importador borraba todo lo fechado después de 1936. El Catastro fecha la última obra, así que las casas rehechas dejaban huecos en manzanas antiguas | 51 cuerpos | repuestos sobre su planta, tres pisos como mucho |
| Omitido | Lo que cruzaba el borde del mapa se perdía entero | 8 cuerpos | recortados en el borde; el resto se ve fuera |
| Omitido | Tejados visibles en la ortofoto que el Catastro no trae | 5 | añadidos |
| Desplazado | Ninguno: los contornos coinciden con el Catastro bruto | 0 | — |
| Simplificación deliberada | Casas modernas sueltas, en manzanas sin nada antiguo (33, 52, 53, 60, 62, 67, 69 y 70) | 26 cuerpos | siguen fuera; en azul en el plano |
| Simplificación deliberada | Balcones modernos (2), cuerpos de menos de 3 m² y partes de 0 plantas (patios y sótanos) | — | siguen fuera |

Que la casa repuesta existiera en 1936 con esa planta es **plausible, no documentado**. Para mostrar una casa moderna suelta basta añadir su referencia catastral a `TAMBIEN` en `tools/escenario_aren_real.py`.

## Qué cambia al regenerar

- Antes de tocar nada, regenerar daba exactamente los mismos ficheros.
- Se añaden 64 líneas de edificios. Las anteriores no cambian: ni plantas, ni alturas, ni las 20 puertas. Calles y relieve, idénticos.
- Cambian de sitio parte de los muebles y las matas, y de altura parte de las tapias, porque se reparten al azar entre las casas.
- La bandera «Sol» estaba en un solar que en realidad está edificado: pasa a la Calle del Sol, 10 m más allá.
- Núcleo: nadie aparece ya en un patio sin salida (`World.Enclosed`), solo en mapas con plantas reales.
- Lleva también el arreglo del ruido repetido del menú.

## Comprobado

- Núcleo: 208/208, con 10 casos nuevos. CompileCheck: 0 errores.
- 32 batallas de bots: 14–17 y un empate (antes, 14–18). Atasco medio del 10 % (antes, 9 %).
