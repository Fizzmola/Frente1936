# 15 · Gráficos y efectos

**Conclusión:** probar primero dos ajustes globales (deformación en la gráfica y espacio lineal). Después, desgaste de muros e impactos.

## Canal de render

Unity declaró obsoleto el canal integrado en la versión 6.5. Lo mantiene al menos durante todo 6.7 LTS y aún no ha dicho cuándo lo retira. Aconseja no empezar juegos nuevos con él.

| | Seguir en Built-in | Pasar a URP |
|---|---|---|
| Trabajo ahora | Ninguno | Reescribir diez sombreadores y el efecto de cámara |
| Recursos externos | Pocos compatibles | La mayoría |
| Llamadas de dibujo | Las actuales | SRP Batcher puede reducir coste; sin medir aquí |
| Riesgo | A medio plazo | Inmediato, sobre un aspecto ya aprobado |

**Recomendación:** no migrar ahora. Hacer una prueba acotada en P3 (RX-032) y decidir con medidas. Hasta entonces, no aumentar el número de sombreadores de superficie.

## Dirección artística

Proporciones realistas, formas sencillas y materiales fotográficos moderados. Lo que más ayuda a la atmósfera, por orden de relación entre resultado y coste:

1. Luz: espacio lineal, sol bajo y sombra menos negra (RX-028).
2. Suciedad y humedad en fachadas (RX-025).
3. Polvo y humo que duran y se acumulan en la calle.
4. Impactos distintos en tierra, piedra, madera y teja.
5. Trozos al romper un muro (RX-031).
6. Especies vegetales reconocibles (RX-026).

## Efectos: qué mirar fuera

- **AirSticker** (MIT): marcas de impacto pegadas a la malla. Hay que comprobar su compatibilidad con nuestro canal.
- **unity-mesh-fracture** (MIT): fragmentos preparados en el editor.
- **grass-bending** (MIT): hierba que se aparta.
- **WarFX y Amplify Occlusion:** productos de Asset Store que aparecen dentro de otros repositorios. No extraer.
