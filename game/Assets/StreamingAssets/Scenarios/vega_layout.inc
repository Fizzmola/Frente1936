# Pueblo de la Vega · trazado compartido por Conquista y Ofensiva (F03-040).
# Pueblo ficticio de 1936; inspiración estructural, no reconstrucción histórica.
# Llegada por la era (oeste) a la Plaza alta; patio de labor y bajada a la Huerta (sur).
# Se entra en los edificios con función, incluidos el cortijo, el taller y la almazara en los flanqueos.
# El resto son fachadas cerradas. Planta: python -I tools/plano_escenario.py pueblo_de_la_vega.scenario plano.png
size 216 150
base 12 204
side 0 Republicanos
side 1 Nacionales

squadsize 8
squad officer support rifle rifle rifle rifle medic assault
squadvariant officer support rifle rifle rifle rifle engineer rifle
squadvariant officer support rifle rifle rifle rifle medic assault
squadvariant officer support rifle rifle rifle rifle sniper rifle
pistols
fieldkits

# ---- Cotas compartidas: el casco se asienta sobre una loma suave, no sobre una losa ------------------------
mesa 111 70 45 64 5.5
# Calzada única: extremos X/Y, anchura y acabado. No hay otra lista en C# ni en el plano.
# Ronda principal: era, frente sur de la Plaza, salida este entre fachadas y Ronda a la Huerta.
street -6 75 39 75 6.4 road
street 39 75 54 78.2 6.4 road
street 54 78.2 105 78.2 6 road
street 105 78.2 109 79.4 6 road
street 109 79.4 112 82 5.5 road
street 112 82 113 86 5.5 road
street 113 86 113 99 5.5 road
street 113 99 113 105 6.4 road
street 113 105 117 112 5.5 road
street 117 112 117 131 5.5 road
street 117 131 116 134 5.5 road
street 116 134 113 136.5 5.5 road
street 113 136.5 109 137 5.5 road
street 109 137 94 137 5.5 road
# Salida este de la iglesia y Callejón Bajo, siempre a pie.
street 116.8 54 116.8 44 2.4 path
street 116.8 44 110 38 2.4 path
street 116.8 64 116.8 58.3 2.4 path
# El Callejón baja a la Plaza y enlaza con la Ronda.
street 116.8 64 112.6 75.8 2.4 path
street 116.8 53.5 116.8 54 2.4 path
# Acceso peatonal de labor: Plaza → patio → puerta sur → interior → salida este → Huerta.
street 101 83.8 94 83.8 2.2 path
street 94 83.8 94 105.5 2.2 path
street 94 105.5 79 105.5 2.2 path
street 79 105.5 77.6 108 2.2 path
street 77.6 108 77.6 111 2.2 path
street 77.6 111 82 112 2.2 path
street 82 112 82 119 2.2 path
street 82 119 82 121 2.2 path
street 82 121 90 121 2.2 path
street 90 121 90 119.5 2.2 path
street 90 119.5 90 114 2.2 path threshold
street 90 114 90 113 2.2 path interior
street 90 113 96 113 2.2 path interior
street 96 113 98.6 113 2.2 path threshold
street 98.6 113 99.8 117 2.2 path
street 99.8 117 100.8 122 2.2 path
street 100.8 122 96 128 2.2 path
# El atajo de la Labor cruza la Huerta entre los bancales y sale al camino bajo.
street 96 128 94 133.2 2.2 path
# Iglesia: portada a la Plaza, pasillo central y salida al Callejón. El atrezo se coloca fuera de estas cintas.
street 106 63.3 106 59.6 2.2 path threshold
street 106 59.6 106 53.8 2.2 path interior
street 106 53.8 113.4 53.8 2.2 path interior
street 113.4 53.8 115.5 53.8 2.2 path threshold
# Ayuntamiento: puerta de la Plaza, vestíbulo y salida lateral a la Ronda; el mostrador queda al este.
street 123 85.6 123 89.4 2.2 path threshold
street 123 89.4 123 94 2.2 path interior
street 123 94 119.4 94 2.2 path interior
street 119.4 94 116 94 2.2 path threshold
# Desembarcos y caminos secundarios, sin sustituir la Ronda.
street 54 126 63 121 3 path
street 52 32 70 33 3 path
street 70 33 90 33 3 path
street 90 33 97 32 3 path
street 162 24 131 20 3 path
street 131 20 118 20 3 path
# El camino del noreste sigue por detrás de los corrales hasta el de las eras altas.
street 118 20 110 22 3 path
street 110 22 106.4 32.2 2.4 path
street 164 126 160 145 3 path
# F03-044: entrada este. Los nacionales llegan por una calle entre las manzanas orientales hasta el borde de la Plaza,
# como los republicanos por la era. Queda a 5 m de la Ronda para no solaparse con ella.
street 222 82.8 160 82.8 5.5 road
street 160 82.8 118 82.8 5.5 road
# Revisión 10: camino del puesto de socorro desde la Ronda hasta su puerta norte (antes, ninguna puerta tocaba calle).
street 120 121.5 134 121.5 2.2 path
street 134 121.5 134 123.5 2.2 path
# Carros y pretiles a los lados de la calle este: cobertura para quien llega desde la base nacional.
cover 140 86 3 1
cover 152 78.5 3 1
street 160 145 119 145 3.5 path
street 119 145 119 139 3.5 path


# Camino de los Corrales: bordea la Plaza por el norte y cruza el cortijo hasta el taller.
street 54.6 74.75 49 69 2.4 path
street 49 69 49 57 2.4 path
street 49 57 54 48 2.4 path
street 54 48 47 40 2.4 path
street 47 40 48 33 2.4 path
street 48 33 52 32 2.4 path
street 110 38 104 33 2.4 path
street 104 33 97.65 32.08 2.4 path
street 118.55 44 122 41.5 2.2 path
street 122 41.5 122 38 2.2 path
street 122 38 131.5 38 2.2 path
street 131.5 38 134.8 38 2 path threshold
street 134.8 38 139 38 2 path interior
street 139 38 142.5 36.3 2 path interior
street 142.5 36.3 147.2 37 2 path interior
street 147.2 37 150.5 37 2 path threshold
street 150.5 37 154 39 2.2 path
street 154 39 157 45 2.2 path
street 157 45 157 57 2.2 path
street 157 57 151 64 2.2 path
street 151 64 147 71 2.2 path
# Del cortijo a la calle este sin pasar por dentro del taller.
street 157.3 60 156.6 68 1.8 path
street 156.6 68 156.3 79.9 1.8 path
street 147 71 143.2 71 2 path threshold
street 143.2 71 140 71 2 path interior
street 140 71 140 77.1 2 path interior
street 140 77.1 140 80.04 2 path threshold

# Senda de la Acequia: enlaza la era, los patios y la Huerta por la ladera.
street 54.6 82 50 83.3 2.4 path
street 50 83.3 50 92 2.4 path
street 50 92 53 99 2.4 path
street 53 99 51.5 115 2.4 path
street 51.5 115 49 122 2.4 path
street 49 122 50 126 2.4 path
street 50 126 54 126 2.4 path
street 63 121 72 122.8 2.4 path
street 72 122.8 82 124 2.4 path
street 82 124 85 123.6 2.4 path
street 85 123.6 85 122.11 2.2 path
# Regreso a la calle este por la almazara y su patio.
street 120.25 112 124 108.5 2.4 path
street 124 108.5 129 108 2.4 path
street 129 108 139.5 110 2.4 path
street 139.5 110 143.5 110 2.4 path
street 143.5 110 146.8 110 2 path threshold
street 146.8 110 151 110 2 path interior
street 151 110 151 104.8 2 path interior
street 151 104.8 151 101.5 2 path threshold
street 151 101.5 159.5 101 2.4 path
street 159.5 101 160 91 2.4 path
street 160 91 160 85.56 2.4 path

# ---- Manzana de la Iglesia y fachada norte de la Plaza ---------------------------------------------------
# Portada a la Plaza (106,61) y salida lateral (115,54) al Callejón de la Iglesia.
house 97 49 18 12 y1@9 x1@5
# Campanario de sillería adosado por fuera al muro norte: macizo en el núcleo, no dentro de la nave.
wall 97 45 4 4
dress tall 97 45 4 4
# Fachada este: viviendas adosadas de distinta profundidad, con un solo callejón funcional.
house 121 49 13 12 x0@5 y1@6
house 121 66 13 12 x0@6 x1@6
# Fachada sur: ayuntamiento; el Callejón Bajo deja el patio abierto a la bajada.
house 118 88 14 12 y0@5 x0@6
# Mostrador del ayuntamiento: cobertura baja que domina la puerta de la Plaza sin cortar el vestíbulo.
cover 126 91 4 1
# Fachada oeste de la Plaza; conserva el Pasaje de la Labor por detrás.
house 82 59 10 14 x1@7 y1@5
# Patio abierto detrás de las fachadas, sin una segunda vivienda sobre la de la era.
# Pozo y mercado en el recinto, no sobre la Ronda ni el paso de labor.
dress well 106 67 2 2
cover 106 67 2 2
cover 117 70 1 3
sandbags 98 71 1 2
sandbags 125 86 1 2
# La barricada del Callejón de la Iglesia abre una alternativa, no una calle muerta.
barricade 115 55 3 2
# Unión baja de la manzana: la Ronda pasa al este, no por encima del muro.
wall 101 101 6 2
# Abrevadero de la entrada nordeste.
cover 118.4 64 2.6 1
breakable 128 62 0.8 5 fence

# ---- Era rural junto al acceso oeste, en terreno bajo -----------------------------------------------------
# Un pajar y dos viviendas bordean la era; el centro queda libre para carros y soldados.
house 60 59 11 12 y1@5 x0@6
house 74 61 8 10
# P3-09: la puerta este (x1@5) daba a un talud de 1,85 m en 2 m contra la terraza de (73,84). Pasa al muro sur, a nivel.
house 58 84 12 10 y0@6 y1@6
house 73 84 7 9
# Vivienda de esquina entre la era y el patio, con acceso desde el Callejón Bajo.
house 82 84 7 10 y0@3.5 x0@5

# ---- Corrales del noroeste y pajares al fondo de las manzanas --------------------------------------------
house 76 38 10 10
breakable 64 44 12 0.6 wall
breakable 62 50 10 0.8 fence
breakable 62 50 0.8 9 fence
breakable 62 58.2 5 0.8 fence
breakable 88 40 0.6 8 wall partial
breakable 88 40 7 0.6 wall destroyed
breakable 88 47.4 7 0.6 wall partial
house 72 16 12 14 x1@7 y1@6
wall 90 10 7 6
cover 98 34 3 1
cover 104 20 1 3
breakable 116 24 0.8 12 fence
breakable 116 24 10 0.8 fence
breakable 120 35.2 8 0.8 fence
sandbags 98 26 1 3
sandbags 117 38 3 1

# ---- Cortijo nordeste, separado del recinto de la Plaza por una calle -------------------------------------
house 134 30 14 12 x0@8 x1@7
cover 135.5 32.5 3 1
breakable 134 46 12 0.6 wall
house 137 66 7 12 x1@5 y1@3 y0@3
cover 141.7 67.1 1.6 1
breakable 124 40 0.6 8 wall partial
breakable 124 40 6 0.6 wall damaged
breakable 119 46 3 0.8 fence

# ---- Entrada nacional: manzana al este de la Ronda --------------------------------------------------------
house 158 68 10 11
house 135 88 10 10
house 148 89 9 9

# ---- Patios de labor detrás de la fachada oeste -----------------------------------------------------------
# Casa de labor en (86,108): puerta sur (90,114) y salida este (96,113) al borde de la Huerta.
house 64 98 11 10 x1@5 y1@6
wall 82 96 4 2
wall 86 96 4 4
house 86 108 10 10 y1@4 x1@5
# Sacos y aperos contra el muro este: cobertura baja junto al atajo, fuera del paso interior.
cover 93 115.5 2.6 1
breakable 60 116 7 0.3 fence
# F03-041: sin la valla que tapaba la puerta sur de la casa del patio (64,98).
breakable 58 116 0.3 5 fence
breakable 98 104 8 0.6 wall partial
breakable 98 104 0.6 7 wall destroyed

# ---- Huerta baja y Pasaje de la Labor --------------------------------------------------------------------
# Escalones de 2,2 m para infantería. El camión sigue por la calzada suave de la Ronda.
dress steps 76.5 108 2.2 3
dress beds 82 121 22 19
house 128 124 12 12 y0@6 x1@6
breakable 122 132 3 0.3 fence
breakable 122 116 3 0.3 fence
breakable 122 126 0.3 7 fence
cover 87 133 4 1
sandbags 103 130 1 3
sandbags 115 118 1 3
breakable 126 113 6 0.8 fence

# ---- Corrales del sureste y campo al fondo ---------------------------------------------------------------
house 146 104 10 10 y0@5 x0@6
cover 152.6 107.2 2.1 1.65
house 146 120 9 12
breakable 132 140 7 0.8 fence
breakable 139 140 7 0.8 fence
breakable 100 142 0.3 4 fence

# ---- Camiones y desembarcos -------------------------------------------------------------------------------
truck 8 75 90 0
dropoff 52 32 0
dropoff 52 77 0
dropoff 54 126 0

# ---- Objetivos: era rural al oeste, Plaza elevada y Huerta baja ------------------------------------------
# Ya no forman tres círculos en una misma recta: cada acceso exige una lectura distinta.
sector Era 47 72 11
# F03-044: almiares alrededor de la era abierta, fuera de la calzada y del desembarco: cobertura baja para la fase 1.
cover 40 65 2 2
cover 54 63 2 2
cover 42 84 2 2
cover 53 84.5 2 2
# Bancales de piedra en la Huerta baja: escalonan la fase 3 sin cerrar el atajo ni la Ronda.
cover 84 126 6 0.8
cover 96 131.5 5 0.8
sector Plaza 111 76 12
sector Huerta 94 128 11
landmark 78 23 Escuela
landmark 106 55 Iglesia
landmark 125 94 Ayuntamiento
landmark 134 130 Puesto de Socorro
landmark 141 36 Cortijo
landmark 140.5 72 Taller
landmark 151 109 Almazara

# ---- Cámaras de comparación: una a pie y otra aérea; interiores y atajo ----------------------------------
camera Plaza 109 81 1.7 188 0
camera General 75 128 62 144 45
camera Iglesia 106 55 1.65 180 3
camera Bajada 79 105.5 1.7 14 8
