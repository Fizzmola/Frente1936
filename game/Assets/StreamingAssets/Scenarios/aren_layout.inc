# Revisión 6: planta provisional compartida; no es una reconstrucción histórica documentada.
# No confundir con el concepto independiente Pueblo de la Vega V2. x hacia el este, y hacia el sur.
name Arén 32 contra 32
map Arén
about Diseño provisional: villa aragonesa partida por el río. Estación al norte, fábrica al este, casco antiguo en una loma y ermita al otro lado del agua. El puente de piedra es el único paso de camiones al sur; no es una reconstrucción histórica medida.
feature Cinco sectores: Estación, Casco antiguo, Puente, Fábrica y Ermita.
feature Tres pasos peatonales sobre el cauce; solo el puente de piedra admite camiones.
feature Relieve de 7 y 14 m: las lomas tapan la vista en la simulación.
feature 76 cuerpos de edificio, 37 con interior accesible; muros, vallas y ruinas destructibles.
feature Camiones por caminos del norte; infantería por calles, puentes y olivares.
size 360 260
base 10 350
side 0 Republicanos
side 1 Nacionales
squadsize 8
squad officer support rifle rifle rifle rifle medic assault
squadvariant officer support rifle rifle rifle rifle engineer rifle
squadvariant officer support rifle rifle rifle rifle medic assault
squadvariant officer support rifle rifle rifle rifle sniper rifle
fieldkits

# ---- relieve: el casco antiguo sobre su loma y el cerro de la ermita al sur del río -----------------------------------
mesa 150 104 30 54 7
mesa 134 236 16 44 14

# ---- sectores ------------------------------------------------------------------------------------------------------
sector Estacion 166 31 12
sector Casco 150 108 12
sector Puente 194 180 11
sector Fabrica 238 87 10
sector Ermita 141 238 10

# ---- barrio ferroviario (norte) -------------------------------------------------------------------------------------
dress rails 14 24 332 8
dress platform 136 19 46 5
# Estación: vestíbulo con salida al andén y oficina.
house 150 6 22 12 y1@5 y1@15 x0@5
landmark 161 12 Estación
dress station 150 6 22 12
house 122 8 10 10 y1@4 x1@4
# Bordes del andén: cobertura baja con un paso frente a la estación.
cover 136 21 12 0.8
cover 170 21 12 0.8
# Tren de mercancías en la vía del norte y vagones en la del sur.
wall 92 25 11 3
dress wagon 92 25 11 3
wall 105 25 11 3
dress wagon 105 25 11 3
wall 188 25 11 3
dress wagon 188 25 11 3
wall 201 25 13 3
dress locomotive 201 25 13 3
wall 236 29 11 3
dress wagon 236 29 11 3
wall 249 29 11 3
dress wagon 249 29 11 3
# Almacenes y depósito de mercancías.
wall 186 6 18 12
dress warehouse 186 6 18 12
house 208 6 16 12 y1@3 y1@11
landmark 216 12 Depósito
wall 230 8 12 10
dress warehouse 230 8 12 10
wall 128 34 3 3
dress tank 128 34 3 3
cover 176 35 2 2
dress crates 176 35 2 2
cover 204 36 3 2
dress crates 204 36 3 2
cover 152 36 1 3
dress crates 152 36 1 3
# Casas de ferroviarios al oeste de la estación.
house 70 8 12 10 y1@5 x1@4
wall 86 8 10 9
dress tall 86 8 10 9
house 262 8 12 10 y1@6 x0@4

# ---- zona industrial (este) -----------------------------------------------------------------------------------------
# Harinera: nave maciza con chimenea y un ala de molienda con entrada.
wall 220 48 24 18
dress factory 220 48 24 18
wall 249 52 3 3
dress chimney 249 52 3 3
house 220 68 16 12 x0@5 y1@9
landmark 228 74 Harinera
house 246 70 14 10 x0@4 y1@7
wall 262 48 12 16
dress warehouse 262 48 12 16
house 263 68 12 12 x0@5 y1@4
house 214 94 14 10 x0@4 y0@8
landmark 221 99 Taller
wall 240 95 16 8
dress sawmill 240 95 16 8
cover 241 105 10 1.2
dress crates 241 105 10 1.2
wall 268 94 5 5
dress tank 268 94 5 5
wall 276 94 5 5
dress tank 276 94 5 5
wall 290 58 7 7
dress mill 290 58 7 7
cover 232 84 2 1.5
dress machinery 232 84 2 1.5
cover 246 88 2 2
dress crates 246 88 2 2
sandbags 225 85 1 3
sandbags 255 83 1 3
breakable 212 108 10 0.6 wall
breakable 258 108 10 0.6 wall partial
house 214 116 12 10 y0@4 x1@5
wall 232 116 10 10
dress tall 232 116 10 10
house 250 118 12 10 y0@6 x0@4
house 288 80 12 10 x0@4 y1@6

# ---- casco antiguo (sobre la loma) ----------------------------------------------------------------------------------
# Torre y lienzos de la antigua muralla, con puertas al norte, oeste y este.
wall 146 74 8 8
dress tower 146 74 8 8
landmark 150 78 Torre
wall 122 77 20 2
dress citywall 122 77 20 2
wall 158 77 18 2
dress citywall 158 77 18 2
wall 120 79 2 14
dress citywall 120 79 2 14
wall 178 79 2 10
dress citywall 178 79 2 10
# Iglesia al norte de la plaza y ayuntamiento al este.
wall 128 88 12 18
landmark 134 97 Iglesia
house 162 90 14 12 y1@5 x0@6
landmark 169 96 Ayuntamiento
house 140 121 10 10 y0@4 x0@5
house 156 122 10 9 y0@3 x1@4
house 165 106 10 12 x0@4 y1@6
house 124 110 10 10 x1@5 y1@5
house 130 124 9 9 y0@3 x1@3
wall 142 84 3 8
dress tall 142 84 3 8
cover 147 103 2 2
dress well 147 103 2 2
cover 155 115 3 1
sandbags 138 108 1 3
sandbags 160 100 3 1
breakable 168 120 0.6 6 wall damaged
wall 178 96 8 10
dress tall 178 96 8 10
wall 168 130 10 8
dress tall 168 130 10 8

# ---- barrio residencial (oeste) -------------------------------------------------------------------------------------
house 68 52 14 12 y1@7 x1@6
landmark 75 58 Escuela
house 90 54 10 9 y1@5 x0@4
house 88 74 12 10 y0@6 x1@5
landmark 94 79 Taberna
house 70 76 10 10 x1@5 y1@5
landmark 75 81 Farmacia
wall 52 56 10 12
dress tall 52 56 10 12
wall 104 46 10 8
dress tall 104 46 10 8
wall 54 76 10 10
dress tall 54 76 10 10
house 60 98 10 10 y0@4 x1@5
house 98 98 10 10 x0@4 y1@5
wall 104 112 8 10
dress tall 104 112 8 10
# Plaza del mercado.
cover 82 110 3 1
dress crates 82 110 3 1
cover 88 118 1 3
house 64 124 12 10 y0@6 x1@4
house 98 126 10 10 x0@5 y0@4
wall 50 118 8 12
dress tall 50 118 8 12
house 78 140 10 10 y0@5 x1@5
wall 94 142 10 10
dress tall 94 142 10 10
house 108 138 10 9 x0@4 y0@5
breakable 112 70 0.6 10 wall
breakable 40 96 8 0.8 fence
breakable 40 96 0.8 10 fence damaged
breakable 82 94 6 0.8 fence
# Corrales.
breakable 32 128 7 0.8 fence
breakable 39 128 7 0.8 fence destroyed
breakable 32 128 0.8 10 fence
wall 34 132 6 6
dress stable 34 132 6 6

# ---- zona sanitaria (orilla norte, al oeste) ------------------------------------------------------------------------
house 32 150 16 12 y0@8 x1@6
landmark 40 156 Puesto de Socorro
cover 52 152 5 4
dress tent 52 152 5 4
breakable 30 165 10 0.6 wall damaged
breakable 40 165 10 0.6 wall

# ---- río, puentes y molino de agua ----------------------------------------------------------------------------------
water 0 174 97 12
dress footbridge 97 173 3 14
water 100 174 88 12
dress bridge 188 171 12 18
water 200 176 98 12
dress railbridge 298 174 6 16
dress rails 298 120 6 54
dress rails 298 190 6 70
water 304 178 56 12
wall 230 163 10 9
dress watermill 230 163 10 9
landmark 235 167.5 Molino
cover 184 168 3 1
cover 201 168 3 1
cover 184 190 3 1
cover 201 192 3 1
sandbags 179 165 3 1
sandbags 206 196 3 1
house 178 148 12 10 y1@6 x0@4
house 204 146 12 10 y1@5 x1@5
wall 160 150 10 10
dress tall 160 150 10 10
house 120 150 12 10 y1@6 x0@4
house 262 146 12 10 y1@4 x0@6
wall 280 146 10 10
dress tall 280 146 10 10

# ---- cerro de la ermita y campo (al sur del río) --------------------------------------------------------------------
house 124 222 10 10 y1@5 x1@5
landmark 129 227 Ermita
dress chapel 124 222 10 10
breakable 146 246 8 0.6 wall destroyed
breakable 146 246 0.6 8 wall partial
breakable 112 240 0.6 7 wall partial
breakable 118 250 8 0.6 wall damaged
cover 152 222 3 2
dress rocks 151 221 5 4
cover 128 208 2 3
dress rocks 127 207 4 5
dress olives 20 194 78 58
dress vines 196 200 60 50
dress field 268 200 80 56
house 50 210 12 10 x1@5 y0@6
wall 66 212 10 8
dress stable 66 212 10 8
house 208 214 14 12 x0@6 y0@7
wall 226 214 12 8
dress stable 226 214 12 8
cover 222 236 2 2
dress well 222 236 2 2
cover 20 200 30 0.6
cover 250 198 0.6 20
cover 176 232 22 0.6
cover 290 228 30 0.6
house 312 126 12 10 x0@5 y0@6
wall 330 70 10 8
dress stable 330 70 10 8

# ---- vehículos ------------------------------------------------------------------------------------------------------
truck 8 44 90 0
truck 352 120 270 1
dropoff 46 40 0
dropoff 42 110 0
dropoff 60 166 0
dropoff 318 42 1
dropoff 320 108 1
dropoff 300 162 1

camera Estacion 165 44 6 0 12
camera Casco 150 126 16 0 24
camera Puente 194 200 6 0 10
camera Fabrica 238 104 5 0 10
camera Ermita 141 252 18 0 22
